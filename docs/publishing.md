# Publishing preview packages

The `Broiler.ECMAScript.*` packages are published to **nuget.org and nowhere else**. `NuGet.config`,
[`eng/verify-feed.ps1`](../eng/verify-feed.ps1),
[`eng/resolve-preview-version.mjs`](../eng/resolve-preview-version.mjs) and the workflows all name one source.

They are one version stream (decision SJL-D-3 of the shared JavaScript libraries programme): every package has the
same `X.Y.Z-preview.N` version, whose floor is in
[`Broiler.ECMAScript/Directory.Build.props`](../Broiler.ECMAScript/Directory.Build.props), and whose tags are
`ecmascript-v*`. The stream moves without either engine's version, and the engines' without it.

## Running a publish

The [`Publish shared libraries`](../.github/workflows/publish-shared.yml) workflow is the only supported route.

1. **Rehearse in CI.** There is no dry-run mode in the workflow. [`Shared libraries`](../.github/workflows/shared-libraries.yml)
   runs on every push to `main` and every pull request: it builds, tests and runs the rules, publishes and runs the
   Native AOT probe, publishes the probe with the JIT and compares the two reports line for line, runs the assurance
   check, packs with package validation, restores the set in an isolated cache, and runs a pristine consumer
   (`scripts/packaging/test_pristine_consumer.py`) from a local feed alone.
2. **Dispatch the workflow** from the Actions tab. Leave `version-suffix` empty, so that the version is resolved
   automatically. The run validates again at that version, pushes the packages, and records the version as a tag.
3. **Move the suffix** in `Broiler.ECMAScript/Directory.Build.props` to the published version. Broiler.JS builds these
   projects from its submodule, and its packages depend on the shared ones at this version, so it must be one a
   consumer can restore.

Pushing an `ecmascript-v0.1.0-preview.N` tag publishes as well. Use it only to publish a specific number.

The repository secret `NUGET_TOKEN` must hold a nuget.org API key that may push `Broiler.ECMAScript.*`. A run fails early
if it does not exist.

**A probe pre-release is packed, never published.** `eng/pack.ps1` also accepts `X.Y.Z-probe.N`, which the resolver never
produces.

## How the version is chosen

The number published is one past the highest this stream has ever **spent**: the union of every version nuget.org reports
for the packages, unlisted ones included, and every `ecmascript-v*` tag of this repository. A deleted version, or a run
that failed half-way, leaves a number the feed does not show, so the tags are read too. The version job therefore checks
out the full history and tags.

**The tags up to `ecmascript-v0.1.0-preview.14` are in
[Broiler.JS](https://github.com/Broiler-Platform/Broiler.JS/tags)**, where the libraries lived until 2026-12-28. nuget.org
has each of those versions, so none can be handed out again here. They are not copied: a tag pushed here starts a publish.

`version-suffix`, or the tag's name, overrides the choice only upwards.

## The compatibility promise

It is enforced rather than stated
([the conventions](../Broiler.ECMAScript/docs/conventions.md), 16):

- **Semantic versioning.** A public API removal or a binary-breaking change is a major version; a
  new API is a minor version; a correction toward the specification is a minor version with its own
  changelog entry under "Observable changes"; a data-version change is a minor version with its own
  entry under "Data". The changelog is [`Broiler.ECMAScript/CHANGELOG.md`](../Broiler.ECMAScript/CHANGELOG.md),
  with the headings Added, Changed, Observable changes and Data in every entry.
- **An API baseline, compared in both directions.** Each library's public types and members, read
  from its built assembly, are committed as `PublicAPI.txt` beside its project file. Rule SL6 fails
  the build's tests on anything public the baseline does not record and on anything the baseline
  records that no longer exists. An intended change regenerates the baseline
  (`BROILER_ECMASCRIPT_UPDATE_API=1 dotnet test Broiler.ECMAScript/Broiler.ECMAScript.Architecture.Tests`)
  and is reviewed as the API change it is.
- **Package validation** runs in every pack (`EnablePackageValidation`). Until a first version is
  published it runs without a baseline; from then on `PackageValidationBaselineVersion` names the
  last published version, and a binary-breaking change fails the pack.
- **Binary compatibility inside a major version is mandatory**, because a process that hosts both
  engines loads one copy of each shared assembly.

## What every package carries

[`eng/Broiler.Packaging.props`](../eng/Broiler.Packaging.props) is vendored from the canonical copy in the aggregate
repository: the licence expression, icon, notices, XML documentation, symbols, deterministic builds and Source Link. The
README a package carries is [`Broiler.ECMAScript/README.md`](../Broiler.ECMAScript/README.md). `eng/pack.ps1` checks each
package's identity, description, README, icon, internal dependencies, assembly, documentation and symbols.
