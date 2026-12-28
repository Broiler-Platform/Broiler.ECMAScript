# Evidence files the code reads

The shared libraries programme's evidence bundles are in
[Broiler.JS](https://github.com/Broiler-Platform/Broiler.JS/tree/main/docs/evidence), where the work was done, and new ones
belong to the repository whose change they show. A path `docs/evidence/...` in this repository's text names a file there.

The files here are the exception: copies, at their old paths, of what this repository's tests and scripts read.

| Here | Read by |
|---|---|
| `sjl-13-001/inputs/` | `LimitsTests` (the deep-nesting corpus) and the probe's fuzz target (the seeds) |
| `sjl-13-001/classification/` | written by `scripts/frontend/classify_parse_corpus.py` |
| `sjl-12-001/catalogue/`, `sjl-12-001/after/parse-corpus-c.tsv.gz` | `scripts/frontend/` |
| `sjl-9-001/locales/` | `scripts/conformance/generate_intl_vectors.py` |

Their contents are held by digests. Do not edit them.
