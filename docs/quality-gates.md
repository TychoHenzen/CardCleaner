# Quality Gates

The repository uses a small set of reproducible gates for the C# Godot project. The CI workflow runs the build and test
jobs on Windows (`windows-latest`) with .NET SDK `8.0.410` and Godot `4.7.1-stable` Mono. By job:
`Unit tests (.NET, no Godot)`, `Build and test (Windows)`, `GdUnit runner fixture` and `NuGet vulnerability check` run
on `windows-latest`, and so does CodeQL's `Analyze C#` (`.github/workflows/codeql.yml`); `GitHub Actions lint`
(`actionlint`) and `quality-guard` run on `ubuntu-latest`.

## Applicability

| Language | Format | Lint/static analysis | Type/build | Test | Coverage | Dependency | CodeQL |
| --- | --- | --- | --- | --- | --- | --- | --- |
| C# | Skipped: no repository formatter is configured. | `dotnet build CardCleaner.csproj --no-restore --configuration Release /p:EnableNETAnalyzers=true /p:EnforceCodeStyleInBuild=true -warnaserror -p:EmitAssetsLogMessages=false` runs the enabled .NET analyzers and code-style checks; `actionlint` validates workflow files. | The same analyzer-enabled build is the type/build gate. | `dotnet test UnitTests` runs the plain .NET unit tier with no Godot process; `Scripts/ci/Run-GdUnit.ps1` runs the GdUnit4 suite at `res://Tests` with Godot headless. | Skipped: no coverage collector or threshold is configured. | `dotnet list CardCleaner.csproj package --vulnerable --include-transitive` checks the complete NuGet graph after restore; the project relies on `net8.0` framework HTTP APIs rather than a direct `System.Net.Http` package. | The CodeQL workflow initializes, autobuilds, and analyzes C#. |
| GDScript | Skipped: no repository formatter is configured. | Skipped: no standalone GDScript linter is configured; `actionlint` does not inspect GDScript. | Skipped: no independent GDScript type/build gate is configured. | Skipped: the configured GdUnit command targets the repository's `res://Tests` suite rather than a separate GDScript suite. | Skipped: no GDScript coverage collector or threshold is configured. | Not applicable: no GDScript package manifest is used. | Not applicable: CodeQL is configured for C# only. |

## Commands

`.github/workflows/ci.yml` is the complete list of CI jobs. Each one is named below by its check name, with the commands
that run it locally from the repository root. CodeQL has a workflow of its own, `.github/workflows/codeql.yml` (check
`Analyze C#`), and no local command here. Add `--no-incremental` to a local build: one that compiles nothing prints no
warnings, so `-warnaserror` passes it.

- `Unit tests (.NET, no Godot)`:
  - Restore the unit test project with `dotnet restore UnitTests/CardCleaner.UnitTests.csproj`.
  - Build it with
    `dotnet build UnitTests/CardCleaner.UnitTests.csproj --no-restore --configuration Debug -warnaserror
    -p:EmitAssetsLogMessages=false`.
  - Run the unit tier with `dotnet test UnitTests`.
  - Print the engine-bound line share with `dotnet run --project tools/engine-share`, which fails the job when the
    command no longer compiles or runs.
  - Check what an export carries with `node tools/export-check/export-check.mjs publish`.
- `Build and test (Windows)`:
  - Restore before building with `dotnet restore CardCleaner.csproj`.
  - Build with analyzers using
    `dotnet build CardCleaner.csproj --no-restore --configuration Release /p:EnableNETAnalyzers=true
    /p:EnforceCodeStyleInBuild=true -warnaserror -p:EmitAssetsLogMessages=false`.
  - Run GdUnit locally with `Scripts/ci/Run-GdUnit.ps1 -GodotBinary <path-to-Godot_v4.7.1-stable_mono_win64.exe>` or set
    `GODOT_BIN`; the runner uses the sibling console executable when available so Windows waits for the actual headless
    process.
  - Download Godot in CI with `Scripts/ci/Install-Godot.ps1`, which retries a failed download or unzip for up to 3
    attempts (15 s, then 30 s apart); `Scripts/ci/Test-InstallGodot.ps1` proves it against a local server.
- `GdUnit runner fixture`:
  - `powershell -NoProfile -ExecutionPolicy Bypass -File Scripts/ci/Test-RunGdUnit.ps1` runs the GdUnit runner against a
    fake Godot. CI adds `-RunnerShell pwsh`, which runs the runner under PowerShell 7.
  - `powershell -NoProfile -ExecutionPolicy Bypass -File Scripts/ci/Test-InstallGodot.ps1` runs the Godot download
    fixture.
  - `node tools/asset-manager/sync.test.mjs` runs the Asset Manager sync fixture.
  - `node tools/e2e/e2e.test.mjs` runs the e2e session prune fixture.
  - `node tools/export-check/export-check.test.mjs` runs the export check fixture.
  - `node tools/strip-psd/strip-psd.test.mjs` runs the fixture of the tool that strips `.psd` names from models.
- `NuGet vulnerability check`:
  - Audit the complete dependency graph with `dotnet list CardCleaner.csproj package --vulnerable --include-transitive`.
- `GitHub Actions lint`:
  - Lint workflows with `go run github.com/rhysd/actionlint/cmd/actionlint@v1.7.12`.
- `quality-guard` (pull requests, and hand-started runs on a branch other than `master`):
  - Run the gate on the committed head with `node .github/quality-gate-local.mjs` (see Quality Gate below).
  - Test the local gate script with `node .github/quality-gate-local.test.mjs`,
    `node .github/quality-gate-upstream.test.mjs` and `node .github/quality-gate-cache.test.mjs`.
  - Test what each kind of CI run does with `node .github/ci-workflow.test.mjs`. It reads `ci.yml` and checks which
    runs take this job, the commit the gate compares with, which run comments and which runs skip the Daily suites.
  - Check the size of `CLAUDE.md` and its docs index with `node .github/claude-md-size.mjs`.
  - Test the pinned scanner with
    `node .github/quality-guard-godot.test.mjs
    --scanner-root=<clone>/packages/quality-guard/skills/quality-refactor/scripts`,
    where `<clone>` is the `cardcleaner-quality-gate/<pinned SHA>` folder the local gate keeps in the system temp
    directory.

The GdUnit runner requires a newly generated `reports/ci/**/results.xml` and fails when its latest report contains
failures or errors. It also fails a run that leaves orphan nodes (GdUnit exit code `101`, see `docs/TESTING.md`); CI
uploads `reports/ci` as the `gdunit-reports` artifact when the Windows build/test job fails, on the daily and
`full=true` runs, on a pull request that runs every suite because the latest finished daily run on `master` is not a
success, and whenever the runner recorded a stall or crash in `reports/ci/interruptions.txt` (so a run that resumed to
green keeps its logs). The `if` condition of the `Upload GdUnit reports` step in `.github/workflows/ci.yml` is the
complete rule.

## Quality Gate

The `quality-guard` pull-request check (`.github/workflows/ci.yml`, dod-guard pinned by SHA) scans the whole checkout at
a pull request's merge base and at HEAD, and judges the files the pull request changes. A high finding that exists only
at HEAD blocks (for line length
that means above 120 columns, as in `.editorconfig`); a finding that was already there never blocks. New medium findings
do not block either, but they are counted and listed. The pull request must also remove at least one medium/high finding
that was already in those files, so medium cleanups count toward the quota. Every pre-existing finding is listed in the
`quality-gate-report` artifact, linked from the pull request's single quality gate comment, so none of them needs an
individual fix. Tighten the policy with the flags on the gate step (`--block-on=medium`,
`--rule-block-on=<rule>:<severity>`, `--fix-medium-high`, `--fix-low`).

A hand-started run on a branch (`gh workflow run ci.yml --ref <branch>`) runs `quality-guard` against `master`: the
gate compares the branch head with its merge base with `master`, fails on the same findings as on a pull request,
uploads the `quality-gate-report` artifact and posts no pull request comment. It runs because GitHub counts a job that
its condition skipped as a passing required check. The run takes the branch's own `ci.yml` and scans the branch head,
not its merge with `master`, so while the branch does not contain `master` its verdict can differ from the pull request
run's. On `master` the job is skipped, as it is on push and daily runs, because `master` is never the head of a pull
request into `master`.

`.quality-guard.json` holds the scan settings (excluded paths and registered attributes), and the gate reads it from
the merge base, so a pull request cannot loosen those settings by editing that file. `excludePaths` keeps copied code
out of the scan (see **Addon code** below).
`registeredAttributes` lists `Service`: the service container builds every `[Service]` class by reflection, so the
`dead-export` rule counts those classes as reached, as it does Godot's `[GlobalClass]`. review-pr's scanner reads the
same file, so CI and reviews judge the same code the same way. The gate step's `--exclude=/.dod-guard/` keeps the
gate's own dod-guard clone out of the scan. The scanner runs unpatched: a Godot case it gets wrong is fixed in
dod-guard, and then the pin moves.

The dod-guard pin and the flags of the gate step (such as `--exclude` and `--block-on`) come from the pull request's
own `.github/workflows/ci.yml`, because GitHub runs a `pull_request` workflow from the pull request's merge commit.
So an edit to the pin or to the gate step judges the pull request that makes it: an added `--exclude` or a moved pin
already applies to that pull request's check and can hide its new findings. A reviewer should read such an edit
closely.

The line-length limit comes from the pull request's own tree too: the scan of HEAD reads `max_line_length` from that
tree's `.editorconfig`, and for a JavaScript or TypeScript file a `biome.json` or `biome.jsonc` there can set the width
instead. So raising the width applies to that pull request's check: new lines over 120 columns stop blocking up to the
new width, and old long lines in its changed files count as removed for the cleanup quota. A reviewer should read such
an edit closely too.

**Addon code.** The C# files this project wrote or patched inside the copied addons are scanned:
`addons/saveable/ILoadsFirst.cs` and `addons/saveable/SaveSystem.cs`, and the four files of `addons/gdUnit4/src/dotnet`
(`GdUnit4CSharpApi.cs`, `MainThreadSuiteExecutor.cs`, `SuiteDiscoveryCache.cs`, `SuiteStartWatchdog.cs`). A patched
upstream file is scanned whole, because a finding that was already there never blocks, so its upstream lines only add
to the report. `excludePaths` leaves out all of `addons/asset_manager`, whose changes are made in its fork
(`docs/VENDORED_ADDONS.md`), and the other C# files of `addons/saveable`, which came from upstream (some took compiler
and analyzer cleanups here): `Converters/`, `Extensions/`, `ISaveable.cs`, `NodeSave.cs`, `SaveablePlugin.cs` and
`TreeSave.cs`. The scanner has no include list, so those are named one by one, and a file added to `addons/saveable`
outside the two folders is scanned until an entry names it. `addons/gdUnit4` needs no entry: besides the four files it
holds no code the scanner judges, and the scanner reads its GDScript and scenes only for uses of C# names.
`addons/tile_editor` is ours and is scanned.

`.github/quality-guard-godot.test.mjs` runs the pinned scanner in the `quality-guard` job. It checks which files of the
copied addons the repository's settings scan, so a change to that list changes the test too. On fixtures it checks that
`[GlobalClass]` and `[Service]` classes are reached, so they are no dead exports, and that C# `using` directives count
as imports, so files that open with the same namespace list are not reported as a duplicate block.

Run the same gate locally with `node .github/quality-gate-local.mjs [--base=<sha>]` on the committed head before
pushing. It reads the dod-guard pin, the `--exclude` flags, the block-on setting and every other flag of the gate step
from the `quality-guard` job in the committed head's `.github/workflows/ci.yml`, keeps a clone of that pin in the
system temp directory, and writes `reports/quality-gate-report.md`. A pull request's check runs on the merge of its
branch with `master` instead: the gate job of that merge's `ci.yml`, with `master`'s `.quality-guard.json`. So while
the branch does not contain `origin/master` (as last fetched), the command compares first. It stops, naming each
difference, when `origin/master`'s gate job differs from the branch's or `.quality-guard.json` differs between the merge
base and `origin/master`; otherwise it runs and prints a note that the check, which scans the merge, can still judge
differently. Merging `origin/master` into the branch gives the check's verdict. The gate diffs a base against HEAD, so
the command refuses a dirty working tree: commit or revert first. `.github/quality-gate-parse.mjs` reads `ci.yml`,
`.github/quality-gate-upstream.mjs` compares the branch with `origin/master` and `.github/quality-gate-cache.mjs` keeps
the clone. A hand-edited clone fails the run by name, and so does one that git cannot use, such as a half deleted one:
the message names its folder under the temp directory, and removing that folder makes the next run clone again.
`.github/quality-gate-local.test.mjs`, `.github/quality-gate-upstream.test.mjs` and
`.github/quality-gate-cache.test.mjs` (the last two build throwaway repositories in the temp directory) pin the three
modules and run in the `quality-guard` job.

The `quality-guard` job also runs `node .github/claude-md-size.mjs`, which fails when `CLAUDE.md` passes 16 KB or names
a `docs/` file that does not exist. Every agent session loads `CLAUDE.md`, so it keeps only rules most tasks need and
feature notes go to the matching `docs/` file (see Where Notes Go in `CLAUDE.md`).
