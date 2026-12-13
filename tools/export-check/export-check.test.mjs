// Runs the export check's rules on small fixtures, so it needs no dotnet publish, no Godot and no pck file.
// Usage: node tools/export-check/export-check.test.mjs
import assert from 'node:assert/strict';
import { existsSync, mkdirSync, mkdtempSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import path from 'node:path';
import {
  ALLOWED_ASSEMBLIES, checkPck, checkPublish, checkRestoreFolders, parsePckTable, runPublish, withScratchFolder,
} from './export-check.mjs';

let cases = 0;
function check(name, run) {
  run();
  cases += 1;
  console.log(`ok - ${name}`);
}

/** One pck file table entry: path length, path, offset, size, md5, flags. */
function entryBytes(entryPath, size) {
  const text = Buffer.from(entryPath, 'utf8');
  const padded = Buffer.concat([text, Buffer.alloc((4 - (text.length % 4)) % 4)]);
  const head = Buffer.alloc(4);
  head.writeUInt32LE(padded.length);
  const numbers = Buffer.alloc(8 + 8 + 16 + 4);
  numbers.writeBigUInt64LE(BigInt(size), 8);
  return Buffer.concat([head, padded, numbers]);
}

function tableBytes(entries) {
  const count = Buffer.alloc(4);
  count.writeUInt32LE(entries.length);
  return Buffer.concat([count, ...entries.map((e) => entryBytes(e.path, e.size))]);
}

const goodFiles = [...ALLOWED_ASSEMBLIES, 'CardCleaner.pdb', 'CardCleaner.deps.json'];
const goodEntries = [
  { path: 'project.binary', size: 300 },
  { path: 'Scripts/Core/Interfaces/ILog.cs', size: 1200 },
  { path: 'addons/saveable/plugin.cfg', size: 90 },
];

check('a publish folder with the three allowed assemblies and no test marker passes', () => {
  assert.deepEqual(checkPublish({ files: goodFiles, gameDllText: 'CardCleaner.Scripts.Core' }), []);
});

check('a test package assembly, a satellite assembly and a missing Newtonsoft.Json are each named', () => {
  const files = ['CardCleaner.dll', 'GodotSharp.dll', 'FsCheck.dll', 'cs/Microsoft.CodeAnalysis.resources.dll'];
  assert.deepEqual(checkPublish({ files, gameDllText: '' }), [
    'unexpected assembly in the export: FsCheck.dll',
    'unexpected assembly in the export: cs/Microsoft.CodeAnalysis.resources.dll',
    'missing assembly in the export: Newtonsoft.Json.dll',
  ]);
});

check('test code inside CardCleaner.dll is named by its marker', () => {
  const problems = checkPublish({ files: goodFiles, gameDllText: 'x CardCleaner.Tests.Features.Card y GdUnit4Api z' });
  assert.deepEqual(problems, ['CardCleaner.dll contains "CardCleaner.Tests"', 'CardCleaner.dll contains "GdUnit4"']);
});

check('a pck without files of a skipped folder passes', () => {
  assert.deepEqual(checkPck({ entries: goodEntries }), []);
});

check('every skipped folder is named when a file of it ships', () => {
  const entries = [
    ...goodEntries,
    { path: 'Tests/Scenes/Fixtures/RoundTripOverride.tscn', size: 400 },
    { path: 'UnitTests/Foo.md', size: 10 },
    { path: 'addons/gdUnit4/plugin.cfg', size: 90 },
    { path: 'addons/export_guard/export_policy.gd', size: 500 },
  ];
  assert.deepEqual(checkPck({ entries }), [
    'the pck holds Tests/Scenes/Fixtures/RoundTripOverride.tscn',
    'the pck holds UnitTests/Foo.md',
    'the pck holds addons/gdUnit4/plugin.cfg',
    'the pck holds addons/export_guard/export_policy.gd',
  ]);
});

check('a one-byte .cs stand-in in a skipped folder passes, a .cs source there is named', () => {
  const standIn = [...goodEntries, { path: 'Tests/Features/Card/CardSignatureTest.cs', size: 1 }];
  assert.deepEqual(checkPck({ entries: standIn }), []);
  const source = [...goodEntries, { path: 'addons/gdUnit4/src/dotnet/GdUnit4CSharpApi.cs', size: 5200 }];
  assert.deepEqual(checkPck({ entries: source }), [
    'the pck holds the source of addons/gdUnit4/src/dotnet/GdUnit4CSharpApi.cs (5200 bytes)',
  ]);
});

check('a folder whose name only starts like a skipped one is not a problem', () => {
  const entries = [...goodEntries, { path: 'TestData/notes.tres', size: 20 }];
  assert.deepEqual(checkPck({ entries }), []);
});


check('export configurations that restore into a folder of their own pass', () => {
  const folders = { Debug: 'obj/', Release: 'obj/', ExportDebug: 'obj/export/', ExportRelease: 'obj/export/' };
  assert.deepEqual(checkRestoreFolders(folders), []);
});

check('an export configuration that restores where Debug and Release do is named', () => {
  const folders = { Debug: 'obj/', Release: 'obj/', ExportDebug: 'obj/export/', ExportRelease: 'obj/' };
  assert.deepEqual(checkRestoreFolders(folders), [
    'ExportRelease restores into the folder of Debug: obj/',
    'ExportRelease restores into the folder of Release: obj/',
  ]);
});

check('the file table reader returns every path and size, whatever the padding', () => {
  const entries = [{ path: 'a.gd', size: 1 }, { path: 'dir/b.tscn', size: 22 }, { path: 'c/d/e.cs', size: 0 }];
  assert.deepEqual(parsePckTable(tableBytes(entries)), entries);
});

/** A temp folder of this test run for the scratch folders to be made in, removed with everything in it afterwards. */
function inTempRoot(run) {
  const tempRoot = mkdtempSync(path.join(tmpdir(), 'export-check-test-'));
  try {
    run(tempRoot);
  } finally {
    rmSync(tempRoot, { recursive: true, force: true });
  }
}

/** What a publish leaves in the scratch folder: the allowed assemblies, plus `extra` text in CardCleaner.dll. */
function fakePublish(extra = '') {
  return (scratch) => {
    const out = path.join(scratch, 'pub');
    mkdirSync(out);
    for (const name of ALLOWED_ASSEMBLIES) writeFileSync(path.join(out, name), name === 'CardCleaner.dll' ? extra : '');
    return out;
  };
}

/** Runs `run` without the check's own report lines on the console. */
function quiet(run) {
  const { log, error } = console;
  console.log = () => {};
  console.error = () => {};
  try {
    return run();
  } finally {
    console.log = log;
    console.error = error;
  }
}

const cleanRestore = () => ({
  Debug: 'obj/', Release: 'obj/', ExportDebug: 'obj/export/', ExportRelease: 'obj/export/',
});

check('the scratch folder exists inside the callback, in the temp root, and is gone once it returns', () => {
  inTempRoot((tempRoot) => {
    let seen = '';
    const result = withScratchFolder((scratch) => {
      seen = scratch;
      assert.ok(existsSync(scratch));
      assert.equal(path.dirname(scratch), tempRoot);
      writeFileSync(path.join(scratch, 'file.txt'), 'x');
      return 42;
    }, tempRoot);
    assert.equal(result, 42);
    assert.ok(seen.startsWith(path.join(tempRoot, 'export-check-')));
    assert.ok(!existsSync(seen));
    assert.deepEqual(readdirSync(tempRoot), []);
  });
});

check('the scratch folder is gone when the callback throws, and the error still reaches the caller', () => {
  inTempRoot((tempRoot) => {
    assert.throws(() => withScratchFolder((scratch) => {
      writeFileSync(path.join(scratch, 'file.txt'), 'x');
      throw new Error('dotnet publish exited with 1');
    }, tempRoot), /dotnet publish exited with 1/);
    assert.deepEqual(readdirSync(tempRoot), []);
  });
});

check('a publish run that passes leaves no scratch folder behind', () => {
  inTempRoot((tempRoot) => {
    const run = () => runPublish(['publish'], { readRestore: cleanRestore, publish: fakePublish(), tempRoot });
    const status = quiet(run);
    assert.equal(status, 0);
    assert.deepEqual(readdirSync(tempRoot), []);
  });
});

check('a publish run that finds a problem leaves no scratch folder behind', () => {
  inTempRoot((tempRoot) => {
    const publish = fakePublish('CardCleaner.Tests');
    const status = quiet(() => runPublish(['publish'], { readRestore: cleanRestore, publish, tempRoot }));
    assert.equal(status, 1);
    assert.deepEqual(readdirSync(tempRoot), []);
  });
});

check('a publish run whose publish throws leaves no scratch folder behind', () => {
  inTempRoot((tempRoot) => {
    const publish = (scratch) => {
      writeFileSync(path.join(scratch, 'half-written.txt'), 'x');
      throw new Error('dotnet publish exited with 1');
    };
    assert.throws(() => runPublish(['publish'], { readRestore: cleanRestore, publish, tempRoot }), /exited with 1/);
    assert.deepEqual(readdirSync(tempRoot), []);
  });
});

check('a publish folder named with --dir is read and left in place, and no scratch folder is made', () => {
  inTempRoot((tempRoot) => {
    const given = path.join(tempRoot, 'given');
    mkdirSync(given);
    fakePublish()(given);
    const publish = () => assert.fail('--dir must not publish');
    const status = quiet(() => runPublish(['--dir=' + path.join(given, 'pub')], { publish, tempRoot }));
    assert.equal(status, 0);
    assert.deepEqual(readdirSync(tempRoot), ['given']);
    assert.ok(existsSync(path.join(given, 'pub', 'CardCleaner.dll')));
  });
});

console.log(`export-check.mjs: ${cases} cases passed`);
