// Checks the local gate in a throwaway repository with origin/master tips.
import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { existsSync, mkdirSync, mkdtempSync, readFileSync, rmSync,
  writeFileSync } from "node:fs";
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

function commit(dir, files, parent) {
  if (parent) git(dir, ["checkout", "-q", "--detach", parent]);
  for (const [path, text] of Object.entries(files)) {
    writeFileSync(join(dir, path), text);
  }
  git(dir, ["add", "-A"]);
  git(dir, ["commit", "-q", "-m", "fixture"]);
  return git(dir, ["rev-parse", "HEAD"]).trim();
}

function fixture(dir) {
  git(dir, ["init", "-q"]);
  for (const pair of SETTINGS) git(dir, ["config", ...pair.split("=")]);
  mkdirSync(join(dir, ".github", "workflows"), { recursive: true });
  const root = commit(dir, { [CI]: ciText, ".quality-guard.json": "{}\n" });
  const on = (files, parent = root) => commit(dir, files, parent);
  const edit = (from, to, text = ciText) => ({ [CI]: text.replace(from, to) });
  const others = ciText.replace("--exclude=/.dod-guard/", "--exclude=/x/")
    .replace("--block-on=high", "--block-on=low --rule-block-on=x:low");
  const newPin = on(edit(PIN, "b".repeat(40), others));
  return {
    branch: on({ "notes.txt": "branch\n" }),
    newPin,
    newConfig: on({ ".quality-guard.json": "{ }\n" }),
    unrelated: on({ "other.txt": "master\n" }),
    unreadable: on(edit("quality-guard gate", "quality-guard x")),
    ownPin: on(edit(PIN, "c".repeat(40)), newPin),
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

const stops = (run, message) => assert.throws(run, { message });

const dir = mkdtempSync(join(tmpdir(), "quality-gate-upstream-"));
try {
  const tips = fixture(dir);
  // 1. A branch that holds origin/master runs its own job, its new pin too.
  assert.equal(noteAt(dir, tips.ownPin, tips.newPin)(), "");
  // 2. origin/master moved the pin and each other setting: all are named.
  const moved = noteAt(dir, tips.branch, tips.newPin);
  stops(moved, new RegExp(`pin TychoHenzen/dod-guard@${PIN} here`));
  stops(moved, /@b{40} on origin\/master/);
  stops(moved, /excludes \/\.dod-guard\/ here, \/x\/ on origin\/master/);
  stops(moved, /block-on high here, low on origin\/master/);
  stops(moved, /flags none here, --rule-block-on=x:low on origin\/master/);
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
  const temp = mkdtempSync(join(dir, "temp-"));
  const env = { ...process.env, TMPDIR: temp, TEMP: temp, TMP: temp };
  const script = here("./quality-gate-local.mjs");
  const options = { cwd: dir, env, encoding: "utf8", windowsHide: true };
  const run = spawnSync(process.execPath, [script], options);
  assert.equal(run.status, 2);
  assert.match(run.stderr, /^quality-gate-local: the quality-guard job/);
  assert.equal(existsSync(join(temp, "cardcleaner-quality-gate")), false);
} finally {
  rmSync(dir, { recursive: true, force: true, maxRetries: 3 });
}

console.log("quality-gate-upstream ok");
