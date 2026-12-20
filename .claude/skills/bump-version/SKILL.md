---
name: bump-version
description: Raise the Lugforth version after any modification (BUILD, the banner of the manual chapters, CLAUDE.md); use at the end of every change set
---

1. Read the current version in `BUILD`: `SetVersions(version='YYYY.MM.DD.N', date='YYYY-MM-DD')`.
2. Today's date (`date +%F`). Same day: N + 1. New day: `YYYY.MM.DD.1`.
3. Change it in the same change set, in three places: `BUILD` (version and date), the banner of the manual
   (`Lugforth vYYYY.MM.DD.N`) in the chapters `docs/en/03_LEARN.md` and `docs/fr/03_LEARN_fr.md` (not in `MANUAL.md`:
   it is generated, rebuild it with `lugforth -e include tools/make_manual.fs -e make-manuals bye`),
   `docs/en/dev/MANUAL-FULL.md`, the "Now ..." sentence of the Version section of `CLAUDE.md`.
4. Check: `grep -rn "<new version>" BUILD CLAUDE.md docs/en/03_LEARN.md docs/fr/03_LEARN_fr.md docs/en/MANUAL.md docs/fr/MANUAL_fr.md`.

Dotted digits on purpose (release workflow, packages and the Android `versionCode` read it). Never commit without
the user's agreement.
