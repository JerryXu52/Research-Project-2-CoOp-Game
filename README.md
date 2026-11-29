# Research Project 2: Co-op Puzzle-Platformer (working title TBD)

**English** | [中文](README.zh-CN.md)

**Team:** Jerry Xu & TongLin
**Engine:** Unity 6.3 LTS (`6000.3.29f1`), 3D (URP), C#
**Category:** Go somewhere unfamiliar. This is our first full game built in Unity.

> **Notice:** this is a non-commercial student project. It's set inside a Blender-like interface as an homage, but it isn't affiliated with or endorsed by the Blender Foundation. MEOW-MUNCH is a fictional brand. See [NOTICE.md](NOTICE.md).
>
> **Current version:** see [Releases](../../releases) and [CHANGELOG.md](CHANGELOG.md). **Dev log:** [docs/DEVLOG.md](docs/DEVLOG.md). All work happens on `main`; every version is tagged and can be restored (see the changelog).

## Current direction
A **3D, two-player local co-op puzzle-platformer** seen from a **fixed high angle, close to isometric**. It draws on two references:

- ***Pode***: two characters with opposite natures who **transform the environment for each other** (symbiotic co-op). Each room is a self-contained **diorama** whose layout is the whole puzzle. The camera moves smoothly between rooms, and there are **no UI prompts**, only visual cues.
- ***River Tails: Stronger Together***: a **fixed, high-angle tracking camera**, **complementary traits and sizes**, and a **two-layer space above and below water**. One character fears water while the other can reach and trigger things underwater.

We're studying how these games are built, not copying their content. Characters, levels and story are our own.

## Story and world
**Polly** (she, the studio's modeler) and **Rick** (he, rigger and animator) are making a TV commercial in **Blender** for **MEOW-MUNCH**, a fictional cat food brand. Its star is a small dark grey cat with yellow-amber eyes, inspired by the cat in *Flow*. The night before the client's deadline, Blender freezes and pulls them into the file. To get out, they have to take the unfinished shot through the whole production pipeline from the inside: **Modeling → Rigging → Animation → Lighting → Rendering**, one level per stage. When the final frame renders, it becomes the door home.

There's no villain, only the **deadline**. If it arrives before they escape, the file closes unsaved, and they and the whole world inside it are gone. Puzzle rooms are untimed, and each level ends with a "deadline run" ahead of a purge wall.

Inside Blender, **Polly** becomes a heavy low-poly **mesh** (solid, casts shadows, sinks into the node layer, extrudes and moves blocks). **Rick** becomes a weightless **armature** (jumps high, draws curves, drives constraints, casts no shadow, invisible in the render). A mesh can't move without an armature, and an armature can't be seen without a mesh, so every room needs both. In the finale they bind into one character.

The look and UI follow **Blender's default dark theme**: a grey viewport with red and green grid axes, Blender orange `#E87D0D` for Polly and Blender blue `#265787` for Rick, a splash-screen title, workspace tabs as the level select, a status bar with the deadline clock, and a pie-menu pause.

The full design (characters, palette and UI, global rules, the deadline, all five levels, progression, and how it maps onto the current code) is in **[docs/GAME_DESIGN.md](docs/GAME_DESIGN.md)**. Character sheets, the three look options and the MEOW-MUNCH logo are in **[docs/CHARACTERS.md](docs/CHARACTERS.md)**. Reference images and credits are in [docs/references](docs/references/README.md).

![MEOW-MUNCH](docs/art/meow-munch-logo.png)

> The playable demo below predates this story and still uses the placeholder names Stone (= Polly) and Sprout (= Rick). Levels 1 and 2 of the new design are planned as a re-skin of it.

## The playable demo (3 levels, greybox)
Two placeholder characters with complementary abilities:

| | **Stone** (P1) | **Sprout** (P2) |
|---|---|---|
| Body | Heavy, slow, small hop (~0.9 m) | Light, fast, high jump (~2 m) |
| Water | Sinks and walks along the riverbed | Can't touch water (returns to the room start) |
| Ability (Act) | Stone glyphs: raise pillars, open underwater valves and sluices | Seed glyphs: grow vines up walls |
| Other | Pushes heavy blocks; weighs down heavy plates | Too light for heavy plates |

Both can climb grown vines. A glyph on the ground **lights up only when the character who can use it is standing close**; that's the only prompt the game gives.

| Level | Rooms | What it teaches |
|---|---|---|
| 1. Two Shapes | Ledge → Shelf | Sprout jumps where Stone can't; Sprout grows a vine so Stone can climb; Stone raises a pillar under Sprout. |
| 2. Riverbed | River → Basin | The underwater layer: Stone dives, turns a valve to raise a log bridge, climbs out by stepping stones, then opens a sluice so the water and the lily pads rise for Sprout. |
| 3. Stone and Stem | Ford → Gate → Shelf | Everything combined: push a block into the river as a stepping stone, hold a heavy plate, grow a vine over a wall, pillar plus vine to the final shelf. |

Each room is a diorama with its own camera framing and is also the respawn point.

### Controls
| | Move | Jump | Act |
|---|---|---|---|
| Stone (P1) | WASD | Space | E |
| Sprout (P2) | Arrow keys | Right Shift | Enter |
| Gamepad (order = player) | Left stick / D-pad | South (A / Cross) | West (X / Square) |

`R` restarts the level, `N` skips to the next one, and holding `Tab` shows the controls.

### Running it
1. Open the project in Unity `6000.3.29f1`.
2. Open `Assets/Game/Scenes/Level01_TwoShapes.unity` and press Play. Levels advance automatically when both players reach the goal arch.
3. To regenerate the levels after changing mechanics, use the menu **Co-op 3D → Build Demo Levels**. Levels are built from code in `Assets/Game/Scripts/Editor/PuzzleLevelBuilder.cs`, so layouts are easy to tweak and review in diffs.

### Tests
`Assets/Game/Tests/PlayMode/DemoLevelTests.cs` holds play-mode regression tests for every mechanic: each character's abilities and limits, vines, pillars, sinking and drowning, valves, rising water and floating pads, push blocks, heavy plates and level completion. Run them from **Window → General → Test Runner → PlayMode** before pushing.

### Project layout
```
Assets/Game/
  Scripts/            Coop3D.Runtime assembly
    Player/           PlayerController (both characters, input, climbing, water, pushing)
    Camera/           CoopCamera (per-room fixed framing, smooth transitions)
    Level/            LevelManager, Room, Goal, KillZone
    Mechanisms/       AbilitySpot, VineGrowth, Climbable, WaterVolume, Floater,
                      PushBlock, PressurePlate, PoweredMover, KinematicMover, Activatable
    Editor/           PuzzleLevelBuilder (generates scenes and materials)
  Tests/PlayMode/     DemoLevelTests
  Scenes/, Materials/ generated by the builder
Assets/_Legacy/OutOfFrame2D/   the first 2D prototype, kept for reference
```

## Project history and rollback points
Every milestone is a **version tag** with a **GitHub Release**. The full list, what changed in each version, and how to roll back are in **[CHANGELOG.md](CHANGELOG.md)**.

| Version | What it is |
|---|---|
| `v0.1.0` | Proposal and empty Unity project |
| `v0.2.0` | The original **"Out of Frame"** 2D prototype (the full proposal is in that version's README) |
| `v0.3.0` | *Biped*-inspired 5-level greybox demo (superseded) |
| `v0.4.0` | *Pode* / *River Tails*-inspired 3-level demo (Stone + Sprout) |
| `v0.5.0`–`v0.7.0` | The pipeline story, Blender setting, characters and MEOW-MUNCH (design docs) |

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

(Jerry is on macOS. To make a Windows `.exe` from a Mac, add the **Windows Build Support (Mono)** module in Hub.)

The editor package **MCP for Unity** (used to drive the editor from Claude Code) is pinned to a fixed commit in `Packages/manifest.json`, so both machines resolve the same version.

## Next steps
- Re-skin the demo as Level 1 (Modeling) and Level 2 (Rigging), then build Animation, Lighting and Rendering (build order in the design doc, section 7).
- Decide the open story questions (design doc, section 8).
- Replace the placeholder primitives with real models (Maya/Blender) and add animation.
- Playtest the three rooms with classmates and tune jump heights, gaps and timings.
- Title screen, level select, sound and a standalone build.

## Tentative split
- **Jerry:** player controllers, co-op mechanics, level building, game flow.
- **TongLin:** character and environment art, animation, UI.
- **Together:** world and story, level design, playtesting, sound, trailer.
