#!/usr/bin/env node
// What does an exported game carry? Two checks, both headless. See tools/export-check/README.md.
//   node tools/export-check/export-check.mjs publish [--dir=<publish folder>]
//     Publishes CardCleaner.csproj the way Godot's export does (ExportRelease) into a scratch folder, or reads a
//     publish folder that already exists (--dir), and fails when test code or a test package would ship. Without
//     --dir it also fails when an export would restore into the folder the Debug and Release builds restore from.
//   node tools/export-check/export-check.mjs pck <exported.pck>
//     Reads the file table of an exported pack and fails when a file of a skipped folder would ship.
// Exit codes: 0 nothing wrong, 1 problems found, 2 the check could not run.
import { spawnSync } from 'node:child_process';
import { closeSync, mkdtempSync, openSync, readdirSync, readFileSync, readSync, rmSync, statSync } from 'node:fs';
import { tmpdir } from 'node:os';
import path from 'node:path';
import process from 'node:process';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');

/** The assemblies an exported game carries: its own, the engine API and the JSON library the save code uses. */
export const ALLOWED_ASSEMBLIES = ['CardCleaner.dll', 'GodotSharp.dll', 'Newtonsoft.Json.dll'];

/** Names that appear inside CardCleaner.dll only when test code or a test package was compiled into it. */
export const TEST_MARKERS = ['CardCleaner.Tests', 'GdUnit4', 'FsCheck', 'NSubstitute', 'Microsoft.CodeAnalysis'];

/** The folders addons/export_guard/export_policy.gd skips, as a pck file table stores them (no res:// prefix). */
export const SKIPPED_FOLDERS = ['Tests/', 'UnitTests/', 'addons/gdUnit4/', 'addons/export_guard/'];

/** The C# exporter adds a one-byte stand-in for every .cs file, whatever an export plugin skips, so the path of a .cs
 * file in a skipped folder may stay in the pck. Its source may not: the largest stand-in allowed is this many bytes. */
export const CS_STAND_IN_MAX_BYTES = 16;

/** Problems in a publish folder: `files` are its relative paths with `/`, `gameDllText` is CardCleaner.dll as
 * latin1. */
export function checkPublish({ files, gameDllText }) {
  const problems = [];
  for (const file of files.filter((f) => f.toLowerCase().endsWith('.dll')).sort()) {
    if (!ALLOWED_ASSEMBLIES.includes(file)) problems.push(`unexpected assembly in the export: ${file}`);
  }
  for (const name of ALLOWED_ASSEMBLIES) {
    if (!files.includes(name)) problems.push(`missing assembly in the export: ${name}`);
  }
  for (const marker of TEST_MARKERS) {
    if (gameDllText.includes(marker)) problems.push(`CardCleaner.dll contains "${marker}"`);
  }
  return problems;
}

/** The configurations whose builds keep the test packages, and the ones Godot builds an export in. */
export const KEPT_CONFIGURATIONS = ['Debug', 'Release'];
export const EXPORT_CONFIGURATIONS = ['ExportDebug', 'ExportRelease'];

/** Problems with where each configuration restores: `folders` maps a configuration name to its restore folder. An
 * export restores no test package, so in a shared folder it breaks the next no-restore build of a kept one. */
export function checkRestoreFolders(folders) {
  return EXPORT_CONFIGURATIONS.flatMap((exported) => KEPT_CONFIGURATIONS
    .filter((kept) => folders[exported] === folders[kept])
    .map((kept) => `${exported} restores into the folder of ${kept}: ${folders[exported]}`));
}

/** Problems in a pck file table: `entries` are { path, size } with the path as stored (no res:// prefix). */
export function checkPck({ entries }) {
  const problems = [];
  for (const { path: entry, size } of entries) {
    if (!SKIPPED_FOLDERS.some((folder) => entry.startsWith(folder))) continue;
    if (!entry.endsWith('.cs')) problems.push(`the pck holds ${entry}`);
    else if (size > CS_STAND_IN_MAX_BYTES) problems.push(`the pck holds the source of ${entry} (${size} bytes)`);
  }
  return problems;
}

/** Reads the file table of a pck (format 4, Godot 4.7) into { path, size } entries. */
export function parsePckTable(table) {
  const count = table.readUInt32LE(0);
  let at = 4;
  const entries = [];
  for (let i = 0; i < count; i++) {
    const length = table.readUInt32LE(at);
    at += 4;
    const entryPath = table.toString('utf8', at, at + length).replace(/\0+$/, '');
    at += length;
    const size = Number(table.readBigUInt64LE(at + 8)); // the offset (8 bytes) comes first, then the size
    at += 8 + 8 + 16 + 4; // offset, size, md5, flags
    entries.push({ path: entryPath, size });
  }
  return entries;
}

export function readPckEntries(file) {
  const fd = openSync(file, 'r');
  try {
    const head = Buffer.alloc(40);
    readSync(fd, head, 0, head.length, 0);
    if (head.toString('latin1', 0, 4) !== 'GDPC') throw new Error(`${file} is not a Godot pck`);
    const format = head.readUInt32LE(4);
    if (format !== 4) throw new Error(`${file} has pck format ${format}; this check reads format 4 (Godot 4.7)`);
    const directoryOffset = Number(head.readBigUInt64LE(32));
    const table = Buffer.alloc(statSync(file).size - directoryOffset);
    readSync(fd, table, 0, table.length, directoryOffset);
    return parsePckTable(table);
  } finally {
    closeSync(fd);
  }
}

function listFiles(dir, prefix = '') {
  return readdirSync(dir, { withFileTypes: true }).flatMap((entry) => {
    const relative = prefix + entry.name;
    return entry.isDirectory() ? listFiles(path.join(dir, entry.name), `${relative}/`) : [relative];
  });
}

/** Runs `use` with a new scratch folder in `tempRoot`, and removes that folder afterwards whether `use` returns or
 * throws, so a run leaves nothing behind in the temp directory. Only the folder made here is removed. */
export function withScratchFolder(use, tempRoot = tmpdir()) {
  const scratch = mkdtempSync(path.join(path.resolve(tempRoot), 'export-check-'));
  try {
    return use(scratch);
  } finally {
    // maxRetries: on Windows a folder a build touched a moment ago can still be held for a few hundred milliseconds.
    rmSync(scratch, { recursive: true, force: true, maxRetries: 5, retryDelay: 200 });
  }
}

/** Publishes the game the way Godot's export does, into `scratch`. The restore folder is redirected into the scratch
 * folder too, so the check writes no restore file into the checkout. */
function publishToScratch(scratch) {
  const out = path.join(scratch, 'pub');
  const intermediate = `${path.join(scratch, 'obj').replaceAll('\\', '/')}/`;
  const run = spawnSync('dotnet', [
    'publish', 'CardCleaner.csproj', '-c', 'ExportRelease', '-r', 'win-x64', '--self-contained', 'false',
    '-p:GodotTargetPlatform=windows', '-p:UseAppHost=false', `-p:BaseIntermediateOutputPath=${intermediate}`,
    '--disable-build-servers', '-nologo', '-clp:ErrorsOnly', '-o', out,
  ], { cwd: root, stdio: 'inherit' });
  if (run.status !== 0) throw new Error(`dotnet publish exited with ${run.status}`);
  return out;
}

/** Asks MSBuild where each configuration restores. It only evaluates the project, so no folder is written. */
function readRestoreFolders() {
  return Object.fromEntries([...KEPT_CONFIGURATIONS, ...EXPORT_CONFIGURATIONS].map((configuration) => {
    const run = spawnSync('dotnet', [
      'msbuild', 'CardCleaner.csproj', `-p:Configuration=${configuration}`,
      '-getProperty:MSBuildProjectExtensionsPath', '-nologo',
    ], { cwd: root, encoding: 'utf8' });
    const folder = run.stdout?.trim();
    if (run.status !== 0 || !folder) throw new Error(`dotnet msbuild exited with ${run.status}: ${run.stdout}`);
    return [configuration, folder];
  }));
}

function report(problems, what) {
  if (problems.length === 0) {
    console.log(`export-check: ok, ${what}`);
    return 0;
  }
  console.error(`export-check: ${problems.length} problem(s), ${what}`);
  for (const problem of problems) console.error(`  - ${problem}`);
  return 1;
}

/** The problems and the summary of reading one publish folder. */
function checkPublishFolder(dir, restoreProblems) {
  const files = listFiles(dir);
  const gameDllText = files.includes('CardCleaner.dll')
    ? readFileSync(path.join(dir, 'CardCleaner.dll')).toString('latin1')
    : '';
  return report([...restoreProblems, ...checkPublish({ files, gameDllText })], `${files.length} files in ${dir}`);
}

/** The publish command: checks the restore folders and publishes the game into a scratch folder that is removed when
 * the check ends, or only reads the folder --dir names and leaves it alone. `readRestore`, `publish` and `tempRoot`
 * are the seams the tests replace. */
export function runPublish(
  options,
  { readRestore = readRestoreFolders, publish = publishToScratch, tempRoot = tmpdir() } = {},
) {
  const given = options.find((a) => a.startsWith('--dir='))?.slice('--dir='.length);
  if (given) return checkPublishFolder(given, []);
  const restoreProblems = checkRestoreFolders(readRestore());
  return withScratchFolder((scratch) => checkPublishFolder(publish(scratch), restoreProblems), tempRoot);
}

function main(argv) {
  const [command, ...rest] = argv;
  try {
    if (command === 'publish') return runPublish(rest);
    if (command === 'pck' && rest[0]) {
      const entries = readPckEntries(rest[0]);
      return report(checkPck({ entries }), `${entries.length} entries in ${rest[0]}`);
    }
    console.error('usage: export-check.mjs publish [--dir=<publish folder>] | export-check.mjs pck <exported.pck>');
    return 2;
  } catch (error) {
    console.error(`export-check: ${error.message}`);
    return 2;
  }
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  process.exitCode = main(process.argv.slice(2));
}
