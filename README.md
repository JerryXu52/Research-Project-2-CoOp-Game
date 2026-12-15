# MEOW-MUNCH

*A two-player co-op puzzle-platformer set inside Blender. Research Project 2.*

**English** | [中文](README.zh-CN.md)

**Team:** Jianrui Xu & TongLin
**Engine:** Unity 6.3 LTS (`6000.3.29f1`), 3D (URP), C#
**Category:** Go somewhere unfamiliar. Our first full 3D game, and our first built as a team.

> **Notice:** this is a non-commercial student project. It's set inside a Blender-like interface as an homage, but it isn't affiliated with or endorsed by the Blender Foundation. MEOW-MUNCH is a fictional brand. See [NOTICE.md](NOTICE.md).
>
> **Current version:** see [Releases](../../releases) and [CHANGELOG.md](CHANGELOG.md). **Dev log:** [docs/DEVLOG.md](docs/DEVLOG.md). All work happens on `main`; every version is tagged and can be restored (see the changelog).

## Watch the demo
[![Watch the MEOW-MUNCH demo on YouTube](docs/screenshots/readme_video.jpg)](https://youtu.be/IZYMUyNXTZo)

**[▶ Watch on YouTube](https://youtu.be/IZYMUyNXTZo)** (12:45): the whole game from the title screen to the credits, including the settings and all eight languages. Both characters are played by a script. Jump to: [Getting Started](https://youtu.be/IZYMUyNXTZo?t=41) · [Modeling](https://youtu.be/IZYMUyNXTZo?t=105) · [Rigging](https://youtu.be/IZYMUyNXTZo?t=207) · [Animation](https://youtu.be/IZYMUyNXTZo?t=291) · [Lighting](https://youtu.be/IZYMUyNXTZo?t=436) · [Rendering](https://youtu.be/IZYMUyNXTZo?t=611)

## Screenshots
| ![Title screen](docs/screenshots/readme_title.jpg) | ![Modeling: Polly slides a box into place as a step](docs/screenshots/readme_modeling.jpg) |
|:---:|:---:|
| Title screen | **Modeling:** Polly slides a box into place as a step |
| ![Rigging: Rick poses leg bones into a ramp](docs/screenshots/readme_rigging.jpg) | ![Animation: Rick keyframes a paw that will carry them across](docs/screenshots/readme_animation.jpg) |
| **Rigging:** Rick poses leg bones into a ramp | **Animation:** Rick keyframes a paw that will carry them across |
| ![Lighting: only what the lamp lights is solid](docs/screenshots/readme_lighting.jpg) | ![Rendering: tiles exist only inside the camera's view](docs/screenshots/readme_rendering.jpg) |
| **Lighting:** only what the lamp lights is solid | **Rendering:** tiles exist only inside the camera's view |

## Play it
Download the latest packaged build from [v0.33.1](../../releases/tag/v0.33.1) (later versions are source only for now): `MEOW-MUNCH-…-mac.zip` (macOS, Apple Silicon and Intel) or `MEOW-MUNCH-…-windows.zip` (Windows 10/11, 64-bit). Two players share one keyboard or use gamepads. The builds aren't code-signed, so the first launch needs one extra click; each zip's READ-ME-FIRST.txt says where.

## The game
A **3D, two-player local co-op puzzle-platformer** set inside Blender, seen from a high-angle shared camera.

**Polly** (she, the studio's modeler) and **Rick** (he, rigger and animator) are making a TV commercial in **Blender** for **MEOW-MUNCH**, a fictional cat food brand. Its star is a small dark grey cat with yellow-amber eyes, inspired by the cat in *Flow*. The night before the deadline, Blender freezes and pulls them into the file. To get out, they have to finish the commercial from the inside, one department at a time: **Modeling → Rigging → Animation → Lighting → Rendering**. There's no villain, only the **deadline**. By default, missing it makes Blender "crash": the room goes back to its autosave and the client grants two more minutes. **Settings** also offer a relaxed mode with no limit and a crunch mode, where the whole department starts over.

**Core logic, the department hand-off:**
- Whoever owns the department holds its tools, which are Blender's modal operations: select, drive it live with the stick, then confirm or cancel.
- While operating you stand still and can't operate what you stand on. The other artist has to move through the scene as it's being built.
- Every room adds a piece of the department's **deliverable** (a ghost shows the target). A level is **published** only when the deliverable is complete and both artists are on the publish pad.

| | **Polly**: a mesh (Blender orange) | **Rick**: an armature (Blender blue) |
|---|---|---|
| Body | heavy, ~1.25 m jump | light, ~2.4 m jump |
| Weight | presses weight pins | too light |
| Light | casts a shadow | casts no shadow |
| Render | shows up in renders | never renders |

| # | Department | Polly holds | Rick holds | Deliverable | Rooms |
|---|---|---|---|---|---|
| 0 | **Getting Started** (practice, no deadline) | Grab | Rotate | practice file | Moving · Selecting · Hand-off · Publish |
| 1 | Modeling | Grab, Scale, Extrude | (traverses) | cat blockout | Head · Body · Tail |
| 2 | Rigging | (her weight) | Rotate bones / controls | cat rig | Spine · Leg · Tail |
| 3 | Animation | Grab (pose) | Insert Keyframe | walk motions | Two Keys · Lift and Paw · Relay |
| 4 | Lighting | Grab (slide lamps) | Rotate (aim lamps) | lit shot | Key Light · Exposure · Three-Point · Golden Hour · The Tower (finale) |
| 5 | Rendering | Grab (dolly, clip, props) | Rotate (pan, clip dial) | final frame | Clip Range · Frustum · Final Frame |

- Full design: **[docs/GAME_DESIGN.md](docs/GAME_DESIGN.md)**.
- Every room and its solution: **[docs/LEVEL_DESIGN.md](docs/LEVEL_DESIGN.md)**.
- Characters, the cat and the MEOW-MUNCH logo: **[docs/CHARACTERS.md](docs/CHARACTERS.md)**.
- Reference images and credits: [docs/references](docs/references/README.md).
- Playtest notes and known issues: **[docs/PLAYTEST.md](docs/PLAYTEST.md)**.
- Quality benchmark and iteration log: **[docs/QUALITY.md](docs/QUALITY.md)**.
- Benchmark review against commercial co-op games, and what v0.28 changed: **[docs/BENCHMARK_REVIEW.md](docs/BENCHMARK_REVIEW.md)**.
- Producer review (feedback, communication, goals, art), and what v0.29 changed: **[docs/PRODUCER_REVIEW.md](docs/PRODUCER_REVIEW.md)**.

![MEOW-MUNCH](docs/art/meow-munch-logo.png)

### Controls
| | Move | Jump / cancel | Act (select, confirm, use) |
|---|---|---|---|
| Polly (P1) | WASD | Space | E |
| Rick (P2) | Arrow keys | Right Shift | Enter |
| Gamepad (order = player) | Left stick / D-pad | South (A / Cross) | West (X / Square) |

- **Hold Tab or F1**: the controls card (both artists' keys and this department's tools).
- **Hold C** (pad **Y**): look around the whole room. Each room also opens with a short shot of its goal.
- **H** (pad **LB**): read the next hint when the "hint ready" badge shows; otherwise H shows or hides the room tips.
- Every room shows its goal top left. Hints wait until you ask for them (Settings can make them automatic). Prompts float over whatever you can use, and if a press does nothing, a bubble says why.
- **Treats:** a golden MEOW-MUNCH treat is hidden in every room. Touch it to pick it up; a treat sends the kitten off to eat it and keeps it away for a while.
- **High five:** stand side by side and both press act.
- **Ping:** Polly **Q**, Rick **/** or **Right Ctrl**, pad **RB**: point out whatever you face to your partner.
- **Ghosts warm up** as a part gets close to its target, and say "almost!".
- **Client rating:** 1–3 paws per delivery (delivered, on time, every treat in the department).
- **Assistant:** whoever has no tools (Modeling: Rick, Rigging: Polly; elsewhere, whoever is free) **snaps** a partner's "almost" part home with act, and **fixes the file glitch** in each room (+10 s on the clock).
- **Room shapes:** every room has a side area of its own: balconies, terraces, sunken bays, L-shaped decks, a yard with a hole.
- **The kitten** drops in to nap on parts (they can't be used) and ride on heads (slow, no jumping). Walk up to it and press act to shoo it; only your partner can shoo it off your head.
- **Ctrl+Z**, **Backspace** or the pad's **View** button: undo to the last autosave.
- **R**: reopen the file (restart the department).
- **Shift+N**: skip the department (debug).

### Running it
1. Open the project in Unity `6000.3.29f1`.
2. Open `Assets/Pipeline/Scenes/00_Title.unity` and press Play, then choose **New game** (or **Chapters**). Publishing a department fades to the next one; publishing Rendering delivers the commercial and returns to the title. Esc pauses. You can also open any department scene directly.
3. Scenes are generated from code. After changing anything in `Assets/Pipeline/Scripts/Editor/Factory.cs` or `Kit.cs`, run **Pipeline ▸ Build Departments**.
4. **Player build:** **File ▸ Build Profiles ▸ Build** into `Builds/` (git-ignored). To check a build before showing it, launch it with `-smoke <folder>`. It tours every scene by itself, saves a screenshot of each plus the end card, logs `[Smoke]` lines and any errors to the player log, and quits. On macOS: `"Builds/macOS/MEOW-MUNCH.app/Contents/MacOS/Out of Frame" -screen-fullscreen 0 -smoke ~/Desktop/smoke`.

### Tests
`Assets/Pipeline/Tests` holds 129 play-mode tests: the camera (both artists in view in every room), the kitten, each department's tools and limits, every room's solution, the shortcuts that must stay impossible, undo, the deadline modes, publishing, the tutorial, the guidance system, treats, high fives, the room intro, banter, the end card, pings, the ghost feedback, the client rating, the treat model, the set dressing's colours, the hint ladders, the room shapes, glitches and snapping, the Tower finale, parts locking on arrival with no see-through guides, the eight languages, and the playtest fixes. Run them from **Window → General → Test Runner → PlayMode** before pushing.

### Project layout
```
Assets/Pipeline/
  Scripts/                Pipeline.Runtime assembly
    Core/                 Avatar, Motion, Stage, Room, ShotCamera, Hud, Palette
    Tools/                ToolBelt, Selectable, Grabbable, Scalable, Extrudable, Rotatable
    World/                Slot, Switch, Visibility, WeightPlate, Constraint, Powered, PublishPad, Void
    Animation/            Timeline, Animated, TimelineButton, KeyCheck
    Lighting/             StageLamp, LitSurface, ShadowSensor, LightTarget
    Rendering/            RenderCam, ClipWindow, FramedSurface, ReachZone, RenderShot
    Editor/               Kit, Factory (builds the five department scenes)
  Tests/                  Pipeline.Tests (play mode)
  Scenes/, Materials/     generated by the factory
docs/                     design, level design, characters, references, dev log
```

## Project history and rollback points
Every milestone is a **version tag** with a **GitHub Release**. The full list, what changed in each version, and how to roll back are in **[CHANGELOG.md](CHANGELOG.md)**.

| Version | What it is |
|---|---|
| `v0.1.0` | Proposal and empty Unity project |
| `v0.2.0` | The original **"Out of Frame"** 2D prototype (the full proposal is in that version's README) |
| `v0.3.0` | *Biped*-inspired 5-level greybox demo (superseded) |
| `v0.4.0` | *Pode* / *River Tails*-inspired 3-level demo (Stone + Sprout) |
| `v0.5.0`–`v0.9.0` | The pipeline story, Blender setting, characters, MEOW-MUNCH and the first level design (docs; the demo was re-skinned in v0.8.0) |
| `v0.10.0`–`v0.14.0` | **The rebuild from scratch**, one department per version: core + Modeling, Rigging, Animation, Lighting, Rendering |
| `v0.16.0` | Getting Started tutorial + in-game guidance (tips, prompts, feedback, controls card) |
| `v0.17.0` | TongLin's character models and animation; camera fix for PLAYTEST #1 (perspective, fits both artists, see-through occluders) |
| `v0.18.0` | Spine shortcut blocked; camera sweep proves both artists are visible in every room |
| `v0.19.0` | PLAYTEST #2: falls return to safe footing; undo reopens parts finished since the autosave |
| `v0.20.0` | Everything in the poster's style: re-themed palette, ink outlines on the set, rounded plum/coral UI |
| `v0.34.0` | Real-player playtest fixes (TongLin): T shows a room's targets for 0:30, tutorial 3D cursor, longer leash where rooms need it, clearer timeline buttons, lamp beams |
| `v0.33.1` | Lightweight test builds: macOS 44 MB / Windows 35 MB zipped, attached to the release (code stripping + `link.xml`, LZ4HC) |
| `v0.33.0` | Eight languages (Settings → Language): Simplified/Traditional Chinese, US/UK English, Korean, French, Arabic (right to left), Italian; rounded CJK font; same UI size in every language; head key guides in the tutorial only |
| `v0.32.0` | No see-through guides: targets aren't drawn; parts lock the moment they arrive, parts that keep moving never lock |
| `v0.31.0` | The Tower: Lighting's finale, a round 13 m shaft climbed floor by floor (crate, ramp bone, a spiral of light-only ledges) |
| `v0.30.0` | Room shapes (balconies, terraces, sunken bays, L-wings, a yard with a hole) and the assistant's verbs: snap and fix glitches |
| `v0.29.0` | Producer review: hint ladders, warmer/colder ghosts, pings, client rating (1–3 paws), calm set dressing, Blender treat token |
| `v0.28.0` | Benchmark review: room intro and survey camera, hints on request, deadline modes (crash recovery by default), Polly and Rick banter, 21 treats, high fives, end card with your commercial and credits |
| `v0.27.0` | Air walls: no walking or jumping off into the void; doorway hole in Lighting fixed |
| `v0.26.0` | The kitten: naps on parts and rides on heads; shoo it with act (only your partner can shoo it off your head) |
| `v0.25.1` | Removed the move-direction strips from the tops of movable platforms |
| `v0.25.0` | Set dressing: halftone floor print, platform undersides, themed floating props per department |
| `v0.24.0` | Title screen, chapter select with unlocks and best times, pause menu, saved progress and settings, fade transitions |
| `v0.23.0` | Sound and feedback: synthesised sound effects for every action, a music loop per department, particle bursts |
| `v0.22.0` | Harder puzzles: a review room per department (Turnaround, Pounce, Cycle, Golden Hour, Turntable); quality benchmark doc |
| `v0.21.0` | Reach measured to the nearest part of an object (fixes "get closer" next to the bridge); controlled objects turn orange (Polly) / blue (Rick) |

To look at an old version: `git switch --detach v0.4.0`. To start over from one: `git switch -c <new-branch> v0.4.0`. To undo `main` back to a version safely: `git revert --no-edit <version>..HEAD`.

## Unity version (both of us must use this exact version)
We're both on **Unity 6.3 LTS, `6000.3.29f1`** (changeset `96d2fe17529c`). Opening the project in a different editor version can upgrade files and cause merge conflicts, so please install this exact build.

| | Link |
|---|---|
| Release page (all platforms and modules) | https://unity.com/releases/editor/whats-new/6000.3.29f1 |
| **Windows: install through Unity Hub (recommended)** | [unityhub://6000.3.29f1/96d2fe17529c](unityhub://6000.3.29f1/96d2fe17529c) |
| Windows: standalone editor installer (~4.2 GB) | https://download.unity3d.com/download_unity/96d2fe17529c/Windows64EditorInstaller/UnitySetup64-6000.3.29f1.exe |
| Unity Hub download | https://unity.com/download |

**Windows setup:**
1. Install Unity Hub from https://unity.com/download and sign in.
2. Click the `unityhub://` link above (or copy it into your browser's address bar). Hub opens and installs `6000.3.29f1`. GitHub may not make it clickable; if so, go to the release page and click **Install with Unity Hub**.
3. When Hub asks which modules to add, the defaults are enough. Windows builds are already included with the Windows editor.
4. Clone this repo and open it from Hub with **Add → Add project from disk**.

(Jianrui is on macOS. To make a Windows `.exe` from a Mac, add the **Windows Build Support (Mono)** module in Hub.)

The editor package **MCP for Unity** (used to drive the editor from Claude Code) is pinned to a fixed commit in `Packages/manifest.json`, so both machines resolve the same version.

## What we set out to do, and how it changed
**The proposal** ([v0.1.0](../../tree/v0.1.0)): *Out of Frame*, a **2D side-scrolling** two-player co-op puzzle-platformer in the spirit of *Pico Park*: an animator is pulled into their own 3D software and clears one level per pipeline stage (Modeling → Rigging → Animation → Lighting → Rendering) to finish the film. CalArts-style 2D sprites, Pico Park rules (stand on each other's heads, one key, one door). The smallest version that would still count: two complete levels, a title screen and a story intro.

**What stayed:** two-player local co-op where neither player can win alone, one department per level in pipeline order, and mechanics taken from real production work.

**What changed, and why:**
- **2D became 3D, and the world became Blender itself.** The mechanics we wanted (extrude a platform, pose a bone, key a frame, aim a light, frame a camera) are 3D operations. In 2D they could only be imitated, so we moved to a 3D world seen from a high shared camera and set it inside a Blender-like interface, with the rule that every interaction is a real operation of that department. We tried three directions in one night before settling (the 2D prototype, a *Biped*-style greybox, a *Pode*-style demo); each is tagged.
- **Pico Park rules became two roles.** Instead of two identical players stacking on each other, Polly (modeler) moves and scales and Rick (rigger and animator) rotates and keys. Each room needs both skills, which makes the co-op about talking to each other, not only standing in the right place.
- **A story with no villain.** The two artists are making a TV commercial for MEOW-MUNCH, a fictional cat food, and the only enemy is the deadline. Missing it sends you back to the room's autosave, not to game over.
- **2D sprites became 3D characters**, modelled and textured for a high camera.
- **Bigger than the smallest version:** a tutorial, all five departments with several rooms each, a finale tower and an end card, in eight languages, with a playtest with real players and the fixes from it.

## What doesn't work yet
- **PLAYTEST #14 (Animation ▸ Relay):** keying paw B at frame 1 only works by one awkward route. Still open.
- **Two places players get stuck without a bug:** at the top of the Tower nothing says that Rick jumps from the fifth ledge onto the wall; in Frustum the first tile can only be framed with the camera pushed far away.
- **The props from TongLin's sketches** (Meow box, bones, weight plate, publish stage, rotate gizmo) are new and not yet checked in every room.
- **The newest packaged builds are v0.33.1;** later versions run from the Unity project only.
- **Not started:** accessibility (text size, key rebinding) and voice blips for the banter.

## What we learned
### Together
- **Keep the art apart from the gameplay.** Jianrui's code builds the puzzles; TongLin's art goes on at runtime (`KitSkin`, `CatSkin`, the `Level…` scripts) and leaves the colliders and scenes alone. That let two people work on one game at the same time without one breaking the other's puzzles, and K switches the art off to compare.
- **Automated tests prove a puzzle can be solved, not that it can be understood.** Play-mode tests drive Polly and Rick through every room and check there is no shortcut (for example, no single camera setup frames the whole Frustum path). They caught real bugs, such as a decorative prop named "Can" that broke the Final Frame test. But the playtest with real players (docs/PLAYTEST.md) found what the tests couldn't: nobody knew where a box should go, the two artists were held too close together in several rooms, and the timeline's start and end buttons looked the same.
- **Commit small and tag before changing direction.** We tried three directions in one night (2D prototype, a *Biped*-style greybox, a *Pode*-style demo) before the Blender pipeline story. Tagging each one first meant we could always go back.
- **Pull before you start, and write down what changed.** With two people on one `main`, a file edited on both sides blocks the next pull. Pulling first, and keeping CHANGELOG, DEVLOG and PLAYTEST up to date, let each of us see what the other had done without asking.

### Jianrui: lessons learned and reflections
Before this I knew C# and had made one Unity game on my own: a single-player 2D pixel-art puzzle game. This was my first 3D game, my first co-op game, and my first time building one with a partner.

- **Throw it away early.** I dropped three early versions before rebuilding the game around one rule: every action is a real 3D production step. Tagging each version made that safe.
- **Passing tests doesn't mean it's playable.** I hid the target guides, and our automated tests still passed. Then TongLin watched real players, and nobody knew where the box went. Now they can spend 30 seconds of the deadline to see the targets.
- **Test from where the player stands.** Recording a full playthrough showed that Rick couldn't reach a camera he needs in the last room. Our test had missed it because it checked from higher than he stands. I fixed both.
- **AI is fast, but it only checks what you ask.** Claude Code wrote most of my code while I directed the design. The most useful problems still came from my partner and from players, so next time I'd playtest in the first week.

### TongLin
- **My first real teamwork.** This was the first time I built something this big with a partner. We each owned our part (Jianrui the gameplay and levels, me the characters, art and playtesting). I learned that good communication has to be timely and concrete: a screenshot with an arrow, what happened and what should have happened, logged in PLAYTEST, and a line in the CHANGELOG for everything I changed. When my idea was different from Jianrui's, I talked it over with him right away, and we tried to merge both ideas so the game came out more complete. For example, he hid the targets on purpose and I wanted players to have a way out when they're stuck, so we kept them hidden and added a hint that costs time.
- **I drew, a script modelled.** For the props I drew sketches first (the Meow box, the bones, the weight plate, the publish stage, the rotate gizmo), and a Blender Python script built them. When I want another colour or shape, I change a line and run it again. The part I didn't expect: the export to Unity reversed front and back, and the pencils that should stand behind the publish stage stood in front of it. I only saw it by playing.
- **Watching real players taught me the most.** I played with other people and took a screenshot every time someone got stuck. Most of the time nothing was broken; they just couldn't tell what to do. So most of my fixes show more (a 3D cursor where the tutorial cube goes, a target hint you pay for with time, coloured timeline buttons, light beams) instead of making puzzles easier.
- **Git in PowerShell.** I can pull, stash, deal with untracked files that block a merge, and push on my own now. The rule I keep: pull before I start.
- **Working with an AI assistant.** It wrote most of my scripts. It worked best when I was specific: a sketch or a screenshot, an arrow on the problem, and what I expected to see. I still had to check everything in Unity myself, because some mistakes (the reversed pencils, the magenta light beams) only showed up when I played.

## Next steps
See [docs/PRODUCER_REVIEW.md](docs/PRODUCER_REVIEW.md#still-open-recommended-order). In short:
- Playtest with 3–5 pairs at the showcase (two gamepads recommended); log solve times, hint use and ratings.
- Accessibility (text size, rebinding); voice blips for the banter; name the cat.

## Tentative split
- **Jianrui:** player controllers, co-op mechanics, level building, game flow.
- **TongLin:** character and environment art, animation, UI.
- **Together:** world and story, level design, playtesting, sound, trailer.
