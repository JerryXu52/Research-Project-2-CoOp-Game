# Changelog

Every published version has a **git tag** (`vMAJOR.MINOR.PATCH`) and a **GitHub Release**. The day-by-day story of the project is in [docs/DEVLOG.md](docs/DEVLOG.md).

- **MINOR** (`v0.x.0`): a new milestone, such as a new direction, a new level or a new system.
- **PATCH** (`v0.x.y`): fixes and small tweaks.
- We stay below `v1.0.0` until the class showcase build.

## How to roll back

| I want to… | Command |
|---|---|
| Look at an old version (read-only) | `git switch --detach v0.4.0` (then `git switch main` to come back) |
| Start new work from an old version | `git switch -c try-old-idea v0.4.0` |
| Undo `main` back to a version, keeping history (safe, recommended) | `git revert --no-edit v0.6.0..HEAD` then `git push` |
| Download an old version without git | GitHub → **Releases** → pick a version → *Source code (zip)* |

Older names for some versions (`2d-prototype-final`, `biped-style-demo`, `pode-rivertails-demo`, `main-before-overwrite`) still work and point to the same commits.

---

## v0.7.0, 2026-11-29: Characters, cat and MEOW-MUNCH (design v3)
- Polly is a female modeler (Blender orange `#E87D0D`), and Rick is a male rigger and animator (Blender blue `#265787`).
- The commercial's cat is a small dark grey cat with yellow-amber eyes, inspired by the cat in *Flow*, but our own design.
- Added the client's brand, **MEOW-MUNCH**, with a rounded paw-print wordmark (`docs/art/meow-munch-logo.svg`).
- Added three look options for Polly and Rick, with a concept sheet (`docs/CHARACTERS.md`, `docs/art/character-concepts.png`).
- Added freely licensed reference images with credits (`docs/references/`).
- Repository: `main` is the only branch, and versions are now tagged and released. Added `NOTICE`, this changelog and the dev log.

## v0.6.0, 2026-11-29: Design v2, Blender setting
- Renamed the characters Polly and Rick, set the story inside Blender with Blender-style UI, replaced the villain with a deadline, and made a cat food commercial the film. Docs only.

## v0.5.0, 2026-11-29: Pipeline story design v1
- Two animators trapped in their 3D software, with five levels: Modeling → Rigging → Animation → Lighting → Rendering. Mesh and rig co-op. Added `docs/GAME_DESIGN.md`.

## v0.4.0, 2026-11-28: *Pode* / *River Tails*-style 3-level demo (also tag `pode-rivertails-demo`)
- Stone and Sprout greybox demo with vines, pillars, the underwater layer, push blocks and heavy plates. 12 play-mode tests.

## v0.3.0, 2026-11-28: *Biped*-style 5-level demo (also tag `biped-style-demo`), superseded
- A 3D greybox with twin plates, tilting planks and colour gates. One known failing test (plank balance).

## v0.2.0, 2026-11-28: 2D "Out of Frame" prototype (also tag `2d-prototype-final`)
- The first 2D side-scroller prototype, now kept in `Assets/_Legacy/OutOfFrame2D`.

## v0.1.0, 2026-11-28: Proposal and empty Unity project (also tag `main-before-overwrite`)
- Project proposal (EN and zh), Unity 6.3 LTS pin, empty 2D URP project.
