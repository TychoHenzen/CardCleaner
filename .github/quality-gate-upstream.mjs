// A pull request's quality-guard check runs on the merge of its branch with
// master: the gate job of that merge's ci.yml, with master's
// .quality-guard.json. Until a branch holds origin/master, the local run
// compares its own settings with those first.
import { spawnSync } from "node:child_process";
import { fail, git } from "./quality-gate-cache.mjs";
import { parseGate } from "./quality-gate-parse.mjs";

export const UPSTREAM = "origin/master";
const CI_YML = ".github/workflows/ci.yml";
const CONFIG = ".quality-guard.json";
const MERGE_FIRST = `merge ${UPSTREAM} into this branch and rerun`;

function contains(repo, ref) {
  const args = ["merge-base", "--is-ancestor", ref, "HEAD"];
  const result = spawnSync("git", args, { cwd: repo, windowsHide: true });
  if (result.status === 1) return false;
  if (result.status !== 0) fail(`cannot compare HEAD with ${ref}`);
  return true;
}

function settingsOf(gate) {
  return {
    pin: `${gate.repository}@${gate.ref}`,
    excludes: gate.excludes.join(" ") || "none",
    "block-on": gate.blockOn,
    flags: gate.flags.join(" ") || "none",
  };
}

function differences(branch, upstream) {
  const here = settingsOf(branch);
  const there = settingsOf(upstream);
  return Object.keys(here)
    .filter((key) => here[key] !== there[key])
    .map((key) => `${key} ${here[key]} here, ${there[key]} on ${UPSTREAM}`);
}

function upstreamGate(repo) {
  const text = git(repo, ["show", `${UPSTREAM}:${CI_YML}`]);
  try {
    return parseGate(text);
  } catch (error) {
    return fail(`${UPSTREAM}'s ${error.message}; ${MERGE_FIRST}`);
  }
}

function assertSameGate(repo, gate) {
  const found = differences(gate, upstreamGate(repo));
  if (found.length === 0) return;
  fail(
    `the quality-guard job of ci.yml differs from ${UPSTREAM}'s ` +
      `(${found.join("; ")}), and the pull request's check runs the job ` +
      `of their merge; ${MERGE_FIRST}`,
  );
}

function assertSameConfig(repo, base) {
  const mergeBase = git(repo, ["merge-base", base, "HEAD"]).trim();
  const entry = (commit) => git(repo, ["ls-tree", commit, CONFIG]);
  if (entry(mergeBase) === entry(UPSTREAM)) return;
  fail(
    `${CONFIG} differs between the merge base ${mergeBase.slice(0, 8)} ` +
      `and ${UPSTREAM}, and the pull request's check reads ` +
      `${UPSTREAM}'s; ${MERGE_FIRST}`,
  );
}

// Throws when the pull request's check would run other gate settings than
// this run, and returns a note while the branch lacks origin/master.
export function upstreamNote(repo, { gate, base }) {
  if (contains(repo, UPSTREAM)) return "";
  assertSameGate(repo, gate);
  assertSameConfig(repo, base);
  const tip = git(repo, ["rev-parse", "--short=8", UPSTREAM]).trim();
  return (
    `note: this branch does not contain ${UPSTREAM} ${tip}, and the pull ` +
    `request's check scans their merge, so its verdict can still differ; ` +
    `merge ${UPSTREAM} for the same verdict`
  );
}
