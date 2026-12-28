# Broiler.ECMAScript

Libraries for .NET that implement parts of the ECMAScript specification **once**, for both Broiler JavaScript engines:
[Broiler.JS](https://github.com/Broiler-Platform/Broiler.JS) and Broiler.VM's JavaScript profile. They reference neither
engine.

| Package | Holds |
|---|---|
| `Broiler.ECMAScript.Algorithms` | Number conversion, numerics, text, `Date`, time zones, calendars, the Temporal core |
| `Broiler.ECMAScript.Intl` | The Intl algorithms and collation |
| `Broiler.ECMAScript.Frontend` | The tokenizer, the parser, the syntax tree, early errors, the semantic model |
| `Broiler.ECMAScript.Generation` | The data tables' generators, for tests |

[`Broiler.ECMAScript/README.md`](Broiler.ECMAScript/README.md) describes each in full.

## Layout

| Path | Holds |
|---|---|
| [`Broiler.ECMAScript/`](Broiler.ECMAScript/README.md) | The libraries, their tests, the Native AOT probe, the time and Intl data, the design documents |
| [`conformance/`](conformance/vectors/README.md) | The conformance vectors, the parse corpus and the reference datasets, which both engines run |
| `scripts/` | The generators of the vectors and the catalogue, with their reference computations |
| [`data/unicode/pins/`](data/unicode/pins/README.md) | The pinned Unicode archive, which the tests and the probe read |
| `eng/`, `.github/workflows/` | Packing, publishing and CI |

## Building

The .NET 10 SDK, and Python 3.13 for the rules that run the generators.

```bash
dotnet build Broiler.ECMAScript.slnx -c Release
dotnet test Broiler.ECMAScript.slnx -c Release --no-build
```

See [CONTRIBUTING.md](CONTRIBUTING.md) for the other checks CI runs and [docs/publishing.md](docs/publishing.md) for
releases.

## History

The libraries were developed in Broiler.JS until 2026-12-28. Their history up to that day is in this repository's, with new
commit ids; a commit id or a `#N` in a document written before then names Broiler.JS's.

## License

Apache License 2.0; see [LICENSE](LICENSE) and [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
