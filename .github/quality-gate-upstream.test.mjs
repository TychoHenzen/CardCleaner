// Builds a throwaway repository with one branch and several origin/master
// tips in the temp directory, and checks what the local gate does on each.
import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync }
  from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { git } from "./quality-gate-cache.mjs";
import { parseGate } from "./quality-gate-parse.mjs";
import { upstreamNote } from "./quality-gate-upstream.mjs";

const here = (name) => fileURLToPath(new URL(name, import.meta.url));
const CI = ".github/workflows/ci.yml";
const ciText = readFileSync(here("./workflows/ci.yml"), "utf8");
const PIN = parseGate(ciText).ref;
const SETTINGS = ["user.name=gate", "user.email=gate@example.invalid",
  "commit.gpgsign=false", "core.autocrlf=false"];

function commit(dir, files) {
  for (const [path, text] of Object.entries(files)) {
    writeFileSync(join(dir, path), text);
  }
  git(dir, ["add", "-A"]);
  git(dir, ["commit", "-q", "-m", "fixture"]);
  return git(dir, ["rev-parse", "HEAD"]).trim();
}

function commitOn(dir, parent, files) {
  git(dir, ["checkout", "-q", "--detach", parent]);
  return commit(dir, files);
}

function fixture(dir) {
  git(dir, ["init", "-q"]);
  for (const pair of SETTINGS) git(dir, ["config", ...pair.split("=")]);
  mkdirSync(join(dir, ".github", "workflows"), { recursive: true });
  const root = commit(dir, { [CI]: ciText, ".quality-guard.json": "{}\n" });
  const pinned = (ref) => ({ [CI]: ciText.replace(PIN, ref) });
  const unreadable = ciText.replace("quality-guard gate", "quality-guard x");
  const newPin = commitOn(dir, root, pinned("b".repeat(40)));
  return {
    branch: commitOn(dir, root, { "notes.txt": "branch\n" }),
    newPin,
    newConfig: commitOn(dir, root, { ".quality-guard.json": "{ }\n" }),
    unrelated: commitOn(dir, root, { "other.txt": "master\n" }),
    unreadable: commitOn(dir, root, { [CI]: unreadable }),
    ownPin: commitOn(dir, newPin, pinned("c".repeat(40))),
  };
}

function place(dir, head, upstream) {
  git(dir, ["checkout", "-q", "--detach", head]);
  git(dir, ["update-ref", "refs/remotes/origin/master", upstream]);
}

function noteAt(dir, head, upstream) {
  place(dir, head, upstream);
  const gate = parseGate(readFileSync(join(dir, CI), "utf8"));
  const base = git(dir, ["merge-base", "HEAD", "origin/master"]).trim();
  return () => upstreamNote(dir, { gate, base });
}

const stops = (run, pattern) =>
  assert.throws(run, (error) => pattern.test(error.message));

const dir = mkdtempSync(join(tmpdir(), "quality-gate-upstream-"));
try {
  const tips = fixture(dir);
  // 1. A branch that holds origin/master runs its own job, its new pin too.
  assert.equal(noteAt(dir, tips.ownPin, tips.newPin)(), "");
  // 2. origin/master moved the pin: the run stops and names both pins.
  const moved = noteAt(dir, tips.branch, tips.newPin);
  stops(moved, new RegExp(`pin TychoHenzen/dod-guard@${PIN} here`));
  stops(moved, /@b{40} on origin\/master/);
  // 3. origin/master changed .quality-guard.json: the run stops on it.
  const config = noteAt(dir, tips.branch, tips.newConfig);
  stops(config, /^\.quality-guard\.json differs between the merge base/);
  // 4. A job on origin/master that the parser cannot read stops the run.
  const unreadable = noteAt(dir, tips.branch, tips.unreadable);
  stops(unreadable, /^origin\/master's ci\.yml .* no pin step/);
  // 5. The same settings on an older branch: a note names the tip.
  const note = noteAt(dir, tips.branch, tips.unrelated)();
  assert.match(note, /does not contain origin\/master [0-9a-f]{8}/);
  // 6. The command itself stops, with exit 2, before it clones the gate.
  place(dir, tips.branch, tips.newPin);
  const script = here("./quality-gate-local.mjs");
  const options = { cwd: dir, encoding: "utf8", windowsHide: true };
  const run = spawnSync(process.execPath, [script], options);
  assert.equal(run.status, 2);
  assert.match(run.stderr, /^quality-gate-local: the quality-guard job/);
} finally {
  rmSync(dir, { recursive: true, force: true, maxRetries: 3 });
}

console.log("quality-gate-upstream ok");
