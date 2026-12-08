// Pins what each kind of CI run does, by evaluating the expressions of ci.yml
// for that run: which runs take the quality-guard job, what the gate compares
// with, which run comments, and which runs skip the Daily gdUnit suites.
import assert from "node:assert/strict";
import {
  block,
  evaluate,
  found,
  runOf,
  step,
} from "./ci-workflow-reader.mjs";

const PULL = runOf("pull_request", { ref: "refs/pull/7/merge", pr: true });
const BRANCH = runOf("workflow_dispatch", { ref: "refs/heads/codex/a" });
const OTHER_BRANCH = runOf("workflow_dispatch", { ref: "refs/heads/codex/b" });
const MASTER = runOf("workflow_dispatch");
const MASTER_FULL = runOf("workflow_dispatch", { full: true });
const PUSH = runOf("push");
const DAILY = runOf("schedule");

const job = block("  quality-guard:");

// 1. A pull request and a hand-started run on a branch take the quality-guard
// job; every run on master skips it.
const jobIf = found(job, /^ {4}if: >-\n((?: {6}.*\n)+)/m);
const takes = (run) => Boolean(evaluate(jobIf, run));
assert.deepEqual([PULL, BRANCH].map(takes), [true, true]);
assert.deepEqual(
  [MASTER, MASTER_FULL, PUSH, DAILY].map(takes),
  [false, false, false, false],
);

// 2. Hand-started runs on two branches do not cancel each other.
const group = found(job, /group: quality-guard-\$\{\{ (.+) \}\}/);
assert.equal(evaluate(group, PULL), 7);
assert.notEqual(evaluate(group, BRANCH), evaluate(group, OTHER_BRANCH));

// 3. The gate compares a pull request with its base, and a hand-started run
// with the merge base with master, which needs the full history.
const gateStep = step("Block new findings in changed files");
const base = found(gateStep, /--base=\$\{\{ (.+?) \}\}/);
assert.equal(evaluate(base, PULL), "pr-base");
assert.equal(evaluate(base, BRANCH), "merge-base");
assert.doesNotMatch(gateStep, /^ {8}if:/m);
const mergeBaseStep = step("Find the merge base with master");
assert.match(mergeBaseStep, /id: merge_base/);
assert.match(mergeBaseStep, /sha=\$\(git merge-base origin\/master HEAD\)/);
assert.match(mergeBaseStep, /echo "sha=\$sha" >> "\$GITHUB_OUTPUT"/);
const findsBase = found(mergeBaseStep, /^ {8}if: (.+)$/m);
assert.equal(evaluate(findsBase, BRANCH), true);
assert.equal(evaluate(findsBase, PULL), false);
assert.match(job, /fetch-depth: 0/);

// 4. Both upload the report; only the pull request run posts the comment.
const upload = step("Upload the quality gate report");
assert.match(upload, /^ {8}if: always\(\)$/m);
assert.match(upload, /name: quality-gate-report/);
const comment = step("Update the quality gate comment");
const comments = found(comment, /^ {8}if: (.+)$/m);
assert.equal(evaluate(comments, PULL), true);
assert.equal(evaluate(comments, BRANCH), false);

// 5. The daily run and a full hand-started run take every gdUnit suite, as
// does a pull request while the daily run is red; other runs skip the Daily
// suites. No test job is conditional.
const skip = found(step("Run GdUnit tests"), /\$\{\{ (.+) \}\}/);
const RED = { ...PULL, env: { DAILY_RED: "true" } };
for (const run of [DAILY, MASTER_FULL, RED]) {
  assert.equal(evaluate(skip, run), "");
}
for (const run of [MASTER, PUSH, PULL]) {
  assert.equal(evaluate(skip, run), "-SkipDaily");
}
for (const name of ["unit-tests", "build-and-test", "runner-fixture"]) {
  assert.doesNotMatch(block(`  ${name}:`), /^ {4}if:/m);
}

console.log("ci-workflow ok");
