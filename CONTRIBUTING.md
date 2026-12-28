# Contributing

The rules of the code are in [the conventions](Broiler.ECMAScript/docs/conventions.md), and who owns what, how a defect or a
new data version is handled, in [the maintenance guide](Broiler.ECMAScript/docs/maintenance.md).

## What CI runs

[`shared-libraries.yml`](.github/workflows/shared-libraries.yml) runs on every pull request. By hand, from the root:

```bash
dotnet build Broiler.ECMAScript.slnx -c Release
dotnet test Broiler.ECMAScript.slnx -c Release --no-build
node --test eng/resolve-preview-version.test.mjs
python3 -m unittest discover -s scripts/conformance/tests

# The time data's zone table against the host's zic, where there is one
python3 -I Broiler.ECMAScript/data/time/tzdb/check-zic.py

# The assurance artefacts; after a change to a library, "generate" in place of "check" writes them
dotnet tool restore --configfile NuGet.config
dotnet tool run hairs -- assurance check --root Broiler.ECMAScript

# The Native AOT probe over the whole corpus
dotnet publish Broiler.ECMAScript/Broiler.ECMAScript.Probe -c Release -r linux-x64
Broiler.ECMAScript/Broiler.ECMAScript.Probe/bin/Release/net10.0/linux-x64/publish/Broiler.ECMAScript.Probe conformance/vectors

# The packages
pwsh eng/pack.ps1
python3 scripts/packaging/test_pristine_consumer.py
```

## A change an engine needs

Broiler.JS has this repository as the submodule `Broiler.ECMAScript`. Merge the change here first; then a Broiler.JS pull
request moves the submodule to the merged commit and carries the engine's side. Broiler.VM takes the published packages.
