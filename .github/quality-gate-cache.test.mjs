// Checks the gate's clone cache against local clones in a throwaway temp
// folder, so no run here reaches the network.
import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { mkdirSync, mkdtempSync, readFileSync, rmSync,
  writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { ensureCache, git } from "./quality-gate-cache.mjs";
import { parseGate } from "./quality-gate-parse.mjs";

const here = (name) => fileURLToPath(new URL(name, import.meta.url));
const ciText = readFileSync(here("./workflows/ci.yml"), "utf8");
const PIN = parseGate(ciText).ref;
const SETTINGS = ["user.name=gate", "user.email=gate@example.invalid",
  "commit.gpgsign=false", "core.autocrlf=false"];

function commitAll(dir) {
  git(dir, ["init", "-q"]);
  for (const pair of SETTINGS) git(dir, ["config", ...pair.split("=")]);
  git(dir, ["add", "-A"]);
  git(dir, ["commit", "-q", "-m", "fixture"]);
  return git(dir, ["rev-parse", "HEAD"]).trim();
}

const root = mkdtempSync(join(tmpdir(), "quality-gate-cache-"));
try {
  // The repository the command runs in. Its temp folder lies inside it, so a
  // git that walked up from a broken clone would reach this repository.
  const repo = join(root, "repo");
  mkdirSync(join(repo, ".github", "workflows"), { recursive: true });
  writeFileSync(join(repo, ".github", "workflows", "ci.yml"), ciText);
  const head = commitAll(repo);
  git(repo, ["update-ref", "refs/remotes/origin/master", head]);
  writeFileSync(join(repo, ".git", "info", "exclude"), "/temp/\n");

  const temp = join(repo, "temp");
  const env = { ...process.env, TMPDIR: temp, TEMP: temp, TMP: temp };
  Object.assign(process.env, { TMPDIR: temp, TEMP: temp, TMP: temp });
  const cacheOf = (ref) => join(temp, "cardcleaner-quality-gate", ref);

  // 1. The command stops on a clone whose .git folder is empty, names the
  // folder and says to remove it. The reason shows git read that folder only.
  const broken = cacheOf(PIN);
  mkdirSync(join(broken, ".git"), { recursive: true });
  const script = here("./quality-gate-local.mjs");
  const options = { cwd: repo, env, encoding: "utf8", windowsHide: true };
  const run = spawnSync(process.execPath, [script], options);
  assert.equal(run.status, 2);
  assert.equal(
    run.stderr.trim(),
    `quality-gate-local: ${broken} is a broken clone; remove it by hand ` +
      "and rerun (fatal: not a git repository: '.git')",
  );

  const source = join(root, "source");
  mkdirSync(source);
  writeFileSync(join(source, "tool.mjs"), "// pinned\n");
  const ref = commitAll(source);
  const gate = { repository: "gate/never-cloned", ref };
  const cache = cacheOf(ref);
  git(root, ["clone", "-q", "-c", "core.autocrlf=false", source, cache]);

  // 2. A sound clone is reused as it is: a file git does not track survives.
  const marker = join(cache, ".git", "marker");
  writeFileSync(marker, "kept");
  assert.equal(ensureCache(repo, gate), cache);
  assert.equal(readFileSync(marker, "utf8"), "kept");

  // 3. A hand-edited clone fails by name.
  writeFileSync(join(cache, "tool.mjs"), "// edited\n");
  assert.throws(() => ensureCache(repo, gate), {
    message: `${cache} has local changes; remove it and rerun: M tool.mjs`,
  });

  // 4. A clone that never got the pinned commit is broken too.
  const other = "d".repeat(40);
  git(root, ["clone", "-q", source, cacheOf(other)]);
  assert.throws(
    () => ensureCache(repo, { ...gate, ref: other }),
    (error) => error.message.startsWith(
      `${cacheOf(other)} is a broken clone; remove it by hand and rerun (`,
    ),
  );
} finally {
  rmSync(root, { recursive: true, force: true, maxRetries: 3 });
}

console.log("quality-gate-cache ok");
