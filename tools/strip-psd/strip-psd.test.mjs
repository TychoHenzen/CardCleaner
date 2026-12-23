// Runs strip-psd.mjs on small models built here, so it needs no Assets
// submodule and no Godot.
// Usage: node tools/strip-psd/strip-psd.test.mjs
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import {
  mkdtempSync, readFileSync, realpathSync, rmSync, writeFileSync,
} from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { parse, serialize } from './binary-fbx.mjs';

const script = join(dirname(fileURLToPath(import.meta.url)), 'strip-psd.mjs');

function typed(type, length, write) {
  const bytes = Buffer.alloc(1 + length);
  bytes.write(type);
  write(bytes);
  return bytes;
}

const long = (value) =>
  typed('L', 8, (bytes) => bytes.writeBigInt64LE(BigInt(value), 1));
const int = (value) =>
  typed('I', 4, (bytes) => bytes.writeInt32LE(value, 1));
const text = (value) => typed('S', 4 + value.length, (bytes) => {
  bytes.writeUInt32LE(value.length, 1);
  bytes.write(value, 5, 'latin1');
});

const node = (name, props, children = []) => ({
  name,
  count: props.length,
  props: Buffer.concat(props),
  children,
  terminated: children.length > 0,
});
const type = (name, count) =>
  node('ObjectType', [text(name)], [node('Count', [int(count)])]);
const file = (record, path) => node(record, [text(path)]);
const link = (from, to) => node('C', [text('OO'), long(from), long(to)]);

/** A binary FBX holding the given definitions, objects and connections. */
function model(version, definitions, objects, connections) {
  const header = Buffer.alloc(27);
  header.write('Kaydara FBX Binary');
  header.writeUInt32LE(version, 23);
  const total = definitions.reduce((sum, entry) => sum + entry.children[0].props.readInt32LE(1), 0);
  const nodes = [
    node('Definitions', [], [node('Count', [int(total)]), ...definitions]),
    node('Objects', [], objects),
    node('Connections', [], connections),
  ];
  return serialize({ version, header, nodes, footer: Buffer.alloc(16 + 140, 7) });
}

/**
 * The same model with its footer padded the way SM_Cardboard_Box_01_Closed, SM_Food_Shelf_02 and SM_Rack_B pad it: the
 * 4 zeros before the tail end on a 16-byte boundary (16 more zeros when they would start on one), where `serialize`
 * pads up to the boundary first. The bytes are cut and joined here, so the fixture does not depend on `serialize`.
 */
function paddedLikeSynty(bytes) {
  const footer = parse(bytes).footer;
  const body = bytes.subarray(0, bytes.length - footer.length);
  const id = footer.subarray(0, 16);
  const padding = 16 - ((body.length + id.length + 4) % 16);
  return Buffer.concat([body, id, Buffer.alloc(padding + 4), footer.subarray(-140)]);
}

const mesh = node('Geometry', [long(1)]);
const png = node('Texture', [long(4)], [file('FileName', 'U:/Textures/Atlas.png')]);
const psd = node('Texture', [long(2)], [file('FileName', 'U:/Textures/Atlas.psd')]);
const video = node('Video', [long(3)], [file('Filename', 'U:/Textures/Atlas.PSD')]);

const scratch = realpathSync(mkdtempSync(join(tmpdir(), 'strip-psd-test-')));
const target = join(scratch, 'model.fbx');

function run(bytes) {
  writeFileSync(target, bytes);
  const result = spawnSync(process.execPath, [script, scratch], { encoding: 'utf8', windowsHide: true });
  return { status: result.status, output: result.stdout + result.stderr, bytes: readFileSync(target) };
}

try {
  // 7400 writes 4-byte record numbers and 7700 writes 8-byte ones.
  for (const version of [7400, 7700]) {
    // 1. The .psd texture and video go, with their links and counts. The mesh and the .png texture stay.
    const before = model(version,
      [type('Geometry', 1), type('Texture', 2), type('Video', 1)],
      [mesh, psd, video, png],
      [link(1, 0), link(2, 10), link(3, 2), link(4, 10)]);
    const after = model(version,
      [type('Geometry', 1), type('Texture', 1)],
      [mesh, png],
      [link(1, 0), link(4, 10)]);
    const stripped = run(before);
    assert.equal(stripped.status, 0, stripped.output);
    assert.match(stripped.output, /changed 1 model/);
    assert.ok(stripped.bytes.equals(after), `version ${version}: the stripped model differs from the expected one`);

    // 2. A model that names no .psd is left alone.
    const clean = run(after);
    assert.equal(clean.status, 0, clean.output);
    assert.match(clean.output, /changed 0 model/);
    assert.ok(clean.bytes.equals(after));

    // 3. A .psd name the tool cannot remove stops the run, names the model and leaves it as it was.
    const elsewhere = model(version, [type('Geometry', 1)],
      [node('Geometry', [long(1)], [file('Note', 'Atlas.psd')])], [link(1, 0)]);
    const refused = run(elsewhere);
    assert.notEqual(refused.status, 0);
    assert.match(refused.output, /model\.fbx: names a \.psd outside/);
    assert.ok(refused.bytes.equals(elsewhere));

    // 4. A footer padded the way three of the Synty models pad it is read back byte for byte, and the strip keeps
    // that padding at the new length of the model.
    const synty = paddedLikeSynty(before);
    assert.ok(!synty.equals(before), 'the fixture must pad the footer another way than serialize does');
    assert.ok(serialize(parse(synty)).equals(synty), `version ${version}: the Synty footer does not read back`);
    const cleaned = run(synty);
    assert.equal(cleaned.status, 0, cleaned.output);
    assert.match(cleaned.output, /changed 1 model/);
    assert.ok(cleaned.bytes.equals(paddedLikeSynty(after)), `version ${version}: the Synty footer changed`);

    // 5. Every remainder of the model's length, for both paddings, reads back byte for byte.
    for (let extra = 0; extra < 16; extra += 1) {
      const plain = model(version, [type('Geometry', 1)],
        [node('Geometry', [long(1)], [file('Note', 'n'.repeat(extra))])], [link(1, 0)]);
      for (const bytes of [plain, paddedLikeSynty(plain)]) {
        assert.ok(serialize(parse(bytes)).equals(bytes), `version ${version}: a footer after ${extra} extra bytes`);
      }
    }

    console.log(`ok - FBX ${version}`);
  }
} finally {
  rmSync(scratch, { recursive: true, force: true });
}
