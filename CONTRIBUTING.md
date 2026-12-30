# Contributing

Contributions are welcome! Please open an issue to discuss significant changes before submitting a pull request.

## Prerequisites

- .NET SDK 11.x (required to build the `net11.0` target; the SDK version is pinned in `global.json`)
- .NET 10 runtime (required to run the `net10.0` tests locally)
- Git

The .NET 10 SDK can build the `net10.0` target, but SDK 11.x is required to build `net11.0`.

The CI workflows install both `10.0.x` and `11.0.x` with `actions/setup-dotnet`.

## Building and Testing

Restore with lock files enforced:

```bash
dotnet restore --locked-mode
```

Build both target frameworks:

```bash
dotnet build -c Release --no-restore
```

Run the tests:

```bash
# Run all target frameworks (requires both .NET 10 and .NET 11 runtimes)
dotnet test -c Release --no-build

# Or run a single target framework
dotnet test -c Release --no-build --framework net11.0
```

The test suite uses unit tests with a fake `DbConnection`; Docker and a real database are not required.

## Package Lock Files

`Directory.Build.props` sets `RestorePackagesWithLockFile` to `true`. Each project has a committed `packages.lock.json` file that records the resolved dependency graph for all target frameworks.

- Do not delete or manually edit `packages.lock.json`.
- After changing a package reference or target framework, regenerate the lock files:

  ```bash
  dotnet restore
  # or, to force re-evaluation:
  dotnet restore --force-evaluate
  ```

- Commit the updated `packages.lock.json` together with the project file change.
- CI restores with `dotnet restore --locked-mode`; if a lock file is stale or missing, restore fails with `NU1004`.

## Code Guidelines

- Nullable reference types are enabled in the library and test projects.
- XML documentation generation is enabled for the library; public members should have valid XML docs and builds should remain warning-free.
- Keep tests fast and independent of external services where possible.
- Add or update tests for behavior changes.

## Continuous Integration

The `quality-check.yml` workflow runs on pushes and pull requests targeting `main` and `develop`. It:

- restores dependencies with lock files enforced (`dotnet restore --locked-mode`);
- verifies formatting with `dotnet format --verify-no-changes`;
- builds each target framework with `TreatWarningsAsErrors=true`;
- runs the tests for `net10.0` and `net11.0` with `XPlat Code Coverage` and uploads the coverage reports as workflow artifacts;
- packs the library to verify packaging succeeds.

The `publish.yml` workflow also builds and tests with `TreatWarningsAsErrors=true` before publishing.

## Release and Publishing

The package is published to NuGet by `.github/workflows/publish.yml`.

### Triggers

The publish workflow runs when:

- a tag matching `v*` is pushed, or
- the workflow is manually dispatched (`workflow_dispatch`) from the `main` branch.

The workflow only runs for the `MegaByteMark/intradotnet-dapperextensions` repository.

### Versioning

The package version is defined in `intradotnet-dapperextensions/intradotnet-dapperextensions.csproj`:

```xml
<Version>2.0.0</Version>
```

For a tag-triggered release, the tag must match the project version exactly, for example `v2.0.0` for `<Version>2.0.0</Version>`. The workflow also verifies that the version does not already exist on NuGet.

### Required GitHub and NuGet configuration

Before the first release, configure:

1. A GitHub environment named `nuget-release` with required reviewers and a deployment branch/tag policy (for example, allow `main` and `v*` tags).
2. A NuGet.org Trusted Publishing policy for this repository and workflow, using the same environment name (`nuget-release`).
3. A repository secret named `NUGET_USER` containing the NuGet.org username used by `NuGet/login`.

### Release steps

1. Update `<Version>` in `intradotnet-dapperextensions/intradotnet-dapperextensions.csproj`.
2. If package references changed, regenerate and commit the lock files.
3. Update `README.md` and any release notes as needed.
4. Commit and merge the changes to `main`.
5. Create and push the matching tag:

   ```bash
   git tag v2.0.0
   git push origin v2.0.0
   ```

6. Approve the `nuget-release` environment deployment in GitHub Actions.

Alternatively, run the **Publish to NuGet** workflow manually from `main` via `workflow_dispatch`.

## License

By contributing, you agree that your contributions are licensed under the MIT License.
