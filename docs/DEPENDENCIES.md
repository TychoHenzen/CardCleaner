# NuGet Packages and Dependabot

Read this when you add, remove or bump a NuGet package, or when a Dependabot pull request fails to restore.

## Package Versions

Every NuGet package version lives once, in `Directory.Packages.props` at the repository root (NuGet Central Package
Management). `CardCleaner.csproj` and `UnitTests/CardCleaner.UnitTests.csproj` name their packages with
`<PackageReference Include="..." />` and no `Version`; restore fails with NU1008 when a `PackageReference` carries
one. To add a package, add its `PackageVersion` line to `Directory.Packages.props` and a version-less
`PackageReference` to each project that uses it.

The two projects share the test packages (gdUnit4, FsCheck, NSubstitute). While each project pinned its own versions,
Dependabot bumped only `CardCleaner.csproj`, and the unit test restore then failed with NU1605 (package downgrade). One
version per package keeps both projects in step, and a bump is one edit.

The Godot packages are not in the file. `Godot.NET.Sdk/<version>` in `CardCleaner.csproj` adds `GodotSharp`,
`GodotSharpEditor` and `Godot.SourceGenerators` as implicit references at the editor's version, and Central Package
Management leaves implicit references alone.

## Dependabot

`.github/dependabot.yml` checks NuGet packages and GitHub Actions weekly. Its nuget runs need the `ASSETS_READ_TOKEN`
Dependabot secret to clone the private `Assets/` submodule; `docs/ASSETS.md` explains it and how to renew the token.

The nuget entry ignores these packages, for version and security updates alike:

- `Godot.NET.Sdk`, `GodotSharp` and `Godot.SourceGenerators` must match the Godot editor version CI downloads, so
  they move only with an editor upgrade.
- `Microsoft.CodeAnalysis.CSharp` is the Roslyn compiler API that the dependency gate parses code with
  (`Tests/Architecture/DependencyGate`). Its version must equal the Roslyn version gdUnit4.api brings in: gdUnit4.api
  depends on `Microsoft.CodeAnalysis.CSharp.Workspaces`, which pins `Microsoft.CodeAnalysis.Common` to its own
  version exactly, so a newer `Microsoft.CodeAnalysis.CSharp` alone fails restore with NU1107. When a gdUnit4 update
  moves that Roslyn version, its restore fails with NU1605 or NU1107 on a `Microsoft.CodeAnalysis` package: bump
  `Microsoft.CodeAnalysis.CSharp` in `Directory.Packages.props` to the same version in that pull request.

Dependabot's nuget runs read only `CardCleaner.csproj`, so Dependabot offers no update for `Microsoft.NET.Test.Sdk`,
the one package only the unit tests use. Bump it by hand.
