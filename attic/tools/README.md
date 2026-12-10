# attic/tools

Tools of `tools/` that were replaced by a script in standard Forth (see "Tools: Forth, not
Python" in CLAUDE.md), kept as a reference and to compare outputs.

| here | replaced by | note |
|---|---|---|
| `pack_lib.py` | `tools/pack_lib.fs` | the Forth one follows `lib/MANIFEST`, this one sorts `lib/*.fs`; same zip format |
| `lib_zip_test.sh` | `tools/lib_zip_test.fs` | the shell one needs Python for the packer; run it from the root of the sources |
| `make_pdf.py` | `tools/make_pdf.sh` | `sh` as it only starts `pandoc`; the French PDF now holds the list of words |
