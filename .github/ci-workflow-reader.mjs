// Readers for ci-workflow.test.mjs: the lines of a job or step of ci.yml, and
// the value one of its expressions takes on a given kind of run.
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";

const ciPath = fileURLToPath(new URL("./workflows/ci.yml", import.meta.url));
const ciLines = readFileSync(ciPath, "utf8").split(/\r?\n/);

// The lines indented deeper than `header`, without comments.
export function block(header) {
  const start = ciLines.indexOf(header);
  assert.notEqual(start, -1, `ci.yml has no line "${header}"`);
  const depth = header.search(/\S/);
  const rest = ciLines.slice(start + 1);
  const end = rest.findIndex((line) => {
    const indent = line.search(/\S/);
    return indent >= 0 && indent <= depth;
  });
  return rest
    .slice(0, end < 0 ? rest.length : end)
    .filter((line) => !line.trim().startsWith("#"))
    .join("\n");
}

export const step = (name) => block(`      - name: ${name}`);

export function found(text, pattern) {
  const match = text.match(pattern);
  assert.ok(match, `ci.yml has nothing like ${pattern}`);
  return match[1];
}

// These expressions use only names, strings, !, ==, !=, && and ||, which
// JavaScript reads as GitHub does.
export function evaluate(expression, context) {
  const evaluator = new Function(
    ...Object.keys(context),
    `return (${expression});`,
  );
  return evaluator(...Object.values(context));
}

const NO_PULL_REQUEST = { base: {} };
const PULL_REQUEST = { number: 7, base: { sha: "pr-base" } };

// The contexts GitHub would give the expressions on one run.
export function runOf(event, { ref, full, pr, daily } = {}) {
  const github = { event_name: event, ref: ref ?? "refs/heads/master" };
  github.event = { pull_request: pr ? PULL_REQUEST : NO_PULL_REQUEST };
  const outputs = { sha: pr ? "" : "merge-base" };
  return {
    github,
    inputs: { full },
    env: { DAILY_RED: daily },
    steps: { merge_base: { outputs } },
    always: () => true,
    hashFiles: () => "a hash",
  };
}
