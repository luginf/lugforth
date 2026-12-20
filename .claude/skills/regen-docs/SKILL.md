---
name: regen-docs
description: Regenerate the generated docs (12_WORDS.md, PDF, website) after adding words or editing docs; use whenever a word is added or docs/*.md changes
---

- New or changed primitives (`common/primitives.h`): `out/posix/lugforth tools/primitives_doc.fs` (also remakes `lib/didactic.fs` and the French twin).
- New or changed words: `ninja posix` then `python3 tools/words_reference.py` (rewrites `docs/en/12_WORDS.md` from the built
  interpreters; descriptions come from `tools/words_notes.py` and `attic/oldsite/`). Add a note in `words_notes.py` for
  a word that has no description.
- Docs edited: a chapter (`docs/en/NN_NAME.md`, `docs/fr/NN_NAME_fr.md`) is edited, never `MANUAL.md` / `MANUAL_fr.md`: they are generated, so run `lugforth -e include tools/make_manual.fs -e make-manuals bye` after each change of a chapter. Then `sh tools/make_pdf.sh` (pandoc + xelatex) rebuilds `docs/lugforth_manual.pdf` from the same chapters.
- Website: `ninja posix web`, then `python3 tools/make_pages.py` (pandoc) builds `out/pages`.
- The English docs live in `docs/en/`; the French translation lives in `docs/fr/` (hand written, same file names with the suffix `_fr`: `03_LEARN_fr.md`, so that they can share a flat folder, a stick): when an English doc changes,
  change its French twin in the same change set.
- Then bump the version (skill `bump-version`).
