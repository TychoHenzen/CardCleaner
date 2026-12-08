// Removes the Texture and Video objects that name a .psd file from every binary .fbx under a folder, together with
// their connections and their definition counts. The rest of each model keeps its bytes (docs/ASSETS.md).
// Usage: node tools/strip-psd/strip-psd.mjs <folder, such as Assets>
import { readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { parse, property, serialize, setCount } from './binary-fbx.mjs';

/** The child record that holds the file path of an object. The two spellings differ in one capital. */
const PATH_RECORD = { Texture: 'FileName', Video: 'Filename' };

const child = (node, name) => node.children.find((c) => c.name === name);
const mentionsPsd = (bytes) => bytes.toString('latin1').toLowerCase().includes('.psd');

function namesPsd(object) {
  const file = child(object, PATH_RECORD[object.name]);
  return file !== undefined && /\.psd$/i.test(property(file));
}

/** Definitions counts the objects of each type. A type with none left loses its entry. */
function lowerCounts(definitions, removed) {
  const total = child(definitions, 'Count');
  setCount(total, property(total) - removed.length);
  definitions.children = definitions.children.filter((definition) => {
    if (definition.name !== 'ObjectType') return true;
    const gone = removed.filter((object) => object.name === property(definition)).length;
    if (gone === 0) return true;
    const count = child(definition, 'Count');
    const left = property(count) - gone;
    setCount(count, left);
    return left > 0;
  });
}

/** The model without its .psd textures. */
function strip(bytes) {
  const doc = parse(bytes);
  // A model that cannot be written back unchanged is one this tool does not understand, so it is not edited.
  if (!serialize(doc).equals(bytes)) throw new Error('reading and writing it back changes its bytes');
  const top = (name) => doc.nodes.find((node) => node.name === name);
  const objects = top('Objects');
  const removed = objects.children.filter(namesPsd);
  const ids = new Set(removed.map((object) => property(object)));
  objects.children = objects.children.filter((object) => !removed.includes(object));
  const connections = top('Connections');
  connections.children = connections.children.filter(
    (link) => !ids.has(property(link, 1)) && !ids.has(property(link, 2)));
  lowerCounts(top('Definitions'), removed);
  const stripped = serialize(doc);
  if (mentionsPsd(stripped)) throw new Error('names a .psd outside its Texture and Video objects');
  return stripped;
}

function main(folder) {
  if (!folder) throw new Error('usage: node tools/strip-psd/strip-psd.mjs <folder>');
  let changed = 0;
  for (const name of readdirSync(folder, { recursive: true }).filter((entry) => /\.fbx$/i.test(entry))) {
    const file = join(folder, name);
    const bytes = readFileSync(file);
    if (!mentionsPsd(bytes)) continue;
    try {
      writeFileSync(file, strip(bytes));
    } catch (error) {
      throw new Error(`${file}: ${error.message}`, { cause: error });
    }
    changed += 1;
    console.log(`stripped ${name}`);
  }
  console.log(`changed ${changed} model(s)`);
}

main(process.argv[2]);
