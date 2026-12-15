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

## Full playthrough fixes, 2026-12-15 (not yet released)
Found by having both artists walk the whole game, title to end card, for the demo video.
- **Rendering ▸ Turntable:** Rick can pan the camera from the far deck. It hangs 4 m up, past the normal 3.5 m vertical reach, so from most of the deck he was told it was too high up. The test had checked from higher than he stands; it now uses both artists' real heights.
- **Menus:** notes ("miss it: back to the autosave, +2 min") and sliders no longer overlap their labels, and Arabic rows are fully mirrored.
- **End card:** the "A game by" line is no longer cut off at the bottom.
- **Credits:** Jianrui Xu, by full name, on the title screen and end card in all eight languages, in both READMEs and in NOTICE.
- All 129 tests pass.

## TongLin: sketched props, 2026-12-14 (not yet released)
Five props modelled from TongLin's sketches with a Blender script (`Blender/make_props.py`, or `make_props.bat` on her PC; preview in `Blender/previews/props.png`). They have their own palette (`Textures/Kit_Props.png`), so the department kits are untouched. `KitSkin` puts them on at runtime, like the rest of the kit: colliders, scenes and puzzles are unchanged, and K still switches the kit off to compare.
- **Meow box** (Modeling's scale boxes and extrude columns: BodyBox, Haunch, TailColumn, TailTip): a coral cardboard box with orange tape over the top, "Meow", a paw print and a cat face on both side faces. The tape and the drawings keep their size as the box scales or extrudes.
- **Bones** (Rigging's spine, thigh, shin, femur, tibia, ramp): a tapered cone from a joint ball at the pivot to a smaller ball at the tip. The spine is four vertebrae with joints between them. The cat-tail bones (tail, whip, bridge) stay cat tails.
- **Weight plate** (Polly's pin plates): an orange pad with a blue cross and pink corners. A pink dot floats above it, drops onto the pad and glows while the plate is pressed.
- **Publish stage**: Jerry's pad stays (it still lights up when the shot is ready). His three frame bars become a frame of bones with joint balls, with a row of sharpened pencils behind the pad like mountains.
- **Rig controls** (tail, whip, pendant, the clip dials): Blender's rotate gizmo, a flat red ring with an arrow (the turn) and an upright blue ring, on a navy post.
- Not yet checked in Unity: the decals' facing, and whether the pencils behind each publish pad stand on the floor.
- **Fix (2026-12-15):** the pencils stood in front of the publish pad. The FBX export lands in Unity as (-x, z, -y) of Blender, not (-x, z, y) as the props were authored, so everything along the depth was reversed: the pencils, the bones (wide end at the tip), the gizmo's arrow and the box decals (facing into the box). `make_props.py` now mirrors Blender Y for the export only (`flip_depth`); the pieces are re-exported.
- **Fix (PLAYTEST #17 follow-up):** from the second Play run on, lamp beams were solid magenta and hid Key Light's bridge. Their static material was destroyed at the end of the previous run (the project skips the domain reload) and `??=` doesn't notice that; `LevelLightBeams` and two glow materials in `KitSkin` now check with `== null`.

## v0.34.0, 2026-12-14: real-player playtest fixes
- **Includes TongLin's work** (entry below): fixes for the issues found playtesting v0.33.1 with real players.
- **Fonts re-cut** for the new texts: 目 (Simplified), 夠 (Traditional), 볼 and 족 (Korean) and the minus sign in "−0:30" were missing from the bundled fonts, so they would have come from a system font. Symbols used in the game's code are now included too.
- **Test fix:** `Playtest12_…` compared a colour read back from a material property block exactly; it now allows for rounding.
- 12 new tests; 129 in all. The full run passed 128; the one failure was that test, and the Animation tests pass with the fix.
- No new player builds: the Mac and Windows zips on v0.33.1 don't have these fixes.

## TongLin: real-player playtest, 2026-12-14: issues and fixes (released in v0.34.0)
Found by playtesting v0.33.1 with real players; each issue is in [docs/PLAYTEST.md](docs/PLAYTEST.md) (#3–#17) with a screenshot and a note.

**Playtest issues fixed**
- **#3 Tutorial 3D cursor** (`TutorialCursor`, art layer): in Getting Started ▸ Undo and publish nothing showed where the cube goes. A Blender-style 3D cursor on the floor marks the spot (Polly's orange and cream, ink crosshair); it hides when the cube locks. Tutorial only.
- **#4 Buy the target with time** (`TargetHint`): targets stay hidden (v0.32), but T (pad: left trigger) shows the ghosts of the current room's unfinished parts for 0:30 of the deadline (free without a deadline). Each ghost goes once its part is in place. Texts in all eight languages.
- **#5 Opened doors leave no ghost** (`Visibility`): the tutorial door and Lighting's two doors left a translucent copy of themselves. Parts a switch will show keep their ghost.
- **#10 Modeling ▸ Turnaround: the tail tip can't strand Polly.** It never locks (a stepping stone first, like the tail column), and autosaves now keep hidden parts (`Stage.Autosave`, `Selectable.Seen`), so undo puts the tip back.
- **#11 Rigging ▸ Tail: 28 m leash** (`Room.leash`): Polly couldn't reach the weight pin while Rick stood at the tail control. A room's leash applies only while both artists are in it.
- **#12 Timeline buttons tell start from end** (`TimelineButton`, `Hud.Verb`): go to start is coral, go to end periwinkle (the onion-skin colours), each has a label ("Frame 1", "Play / pause", "Frame 48"), and the prompt names the action instead of "use".
- **#13 Animation ▸ Lift and Paw: the lift can't strand Polly.** It comes keyed low at frame 1 (`Animated.pinStart`, a key players can't replace), so "go to start" always brings it down; it can also be reached from 6 m below (`Selectable.verticalReach`).
- **#15 Animation ▸ Relay: 30 m leash**: with one artist on each deck (18 m apart) neither could move.
- **#16 Lighting ▸ Golden Hour: the stage door stays shut until the sun first lights its sensor** (`ShadowSensor.armOnFirstLight`): it opened, and its billboard was smashed, as the level loaded. The paw smash now plays when Polly's shadow opens the door. *Changes the door's logic before the sun reaches the terrace.*
- **#17 Lamp beams** (`LevelLightBeams`, art layer): every stage lamp shows a faint cone of its range and cone angle while on, so players see where it points and how far it reaches (in the Tower too).

**Still open**
- **#14 Animation ▸ Relay:** paw B's frame-1 key at the far deck is out of reach unless Rick rides it across. A pinned key was tried and taken back.

**Changes made alongside**
- **Leash audit:** every room's solution checked for splits past 17 m. Besides Tail and Relay: Rigging ▸ Pounce 24 m, Lighting ▸ Three-Point 24 m and Golden Hour 26 m, Rendering ▸ Clip Range 22 m, Frustum 28 m and Turntable 24 m. Every other room keeps 17 m (`LeashTests`).
- **Revealed platforms are dressed** (`KitSkin.DressRevealed`): Rick's hidden steps in Body, the Turnaround plank and the exit ledge get the kit's tiles in their own tint (`RevealedTint`).
- **Debug: Shift+J** finishes the current room (every part placed and keyed) and moves both artists to the next room, for playtesting mid-department.
- 12 new tests (`Playtest…` in `ModelingTests`, `RiggingTests`, `AnimationTests`, `LightingTests`, `GuideFreeTests`; `LeashTests`; `DebugSkipRoom_…`). Run for v0.34.0.

## v0.33.1, 2026-12-14: lightweight test builds
Requested by Jerry: the lightest possible build, for Mac and Windows, to send a friend for testing.
- **Managed Stripping Level: High** (Standalone). Unity's and .NET's unused code is removed from player builds; the Mac build's code went from 33 MB to 15 MB.
- **`Assets/link.xml`** keeps the game's own assemblies (`Pipeline.Runtime`, `Assembly-CSharp`) whole. `LevelTitle` reaches `TitleScreen` by reflection, and the logo/billboard atlases are read with `JsonUtility`; the stripper can't see either.
- Builds use **LZ4HC** compression; the Windows build drops Burst's `DoNotShip` debug folder.
- Sizes: macOS (Universal, Apple Silicon + Intel) 142 → 99 MB, **44 MB zipped**; Windows x64 81 MB, **35 MB zipped**. Both zips are attached to this release, each with a READ-ME-FIRST (opening an unsigned build; controls).
- Checked: the Mac build tours every scene with 0 errors, and its title screen and Modeling screenshots draw correctly. The Windows build is cross-built from the Mac with no errors but hasn't been run on Windows yet.
- No gameplay change; 117 tests.

## v0.33.0, 2026-12-14: eight languages
Requested by Jerry: a language switch with Simplified Chinese, Traditional Chinese, English (US), English (UK), Korean, French, Arabic and Italian. Then: keep the UI the same size in every language, keep the typeface consistent, and give both Chinese scripts a rounded font.
- **Settings → Language** comes first in the title screen's and the pause menu's settings. Left/right or confirm cycles the languages, each shown by its own name. The choice is saved, and the first launch follows the system language.
- **Translated on screen only** (`Loc`): game text stays US English inside the game, so saves, tests and reports don't change. Every label goes through `Loc.Label/Size/Height`. Templates such as "Published {0} to the next department" translate their filled-in parts too ("Cat blockout"). Composed text is translated line by line, between rich-text tags, and piece by piece around " · ".
- **Tables** in `Assets/Pipeline/Resources/Loc/<code>.txt` (US English, a tab, then the translation; 450 texts each): every room guide, hint, part, label, message, menu, chatter line, card and the credits. UK English lists only what differs ("Modelling", "metres").
- **Arabic** is shaped (joined letter forms, lam-alef) and laid out right to left: lines are wrapped by hand, Latin names, keys and numbers keep their order, brackets mirror, and paragraphs align right.
- **Fonts**: Chinese (both scripts) and Korean use **Resource Han Rounded**, Arabic uses Noto Sans Arabic. Both are bundled under the SIL OFL and cut down to the characters the game uses (about 1 MB in all). Their line height matches the built-in font, so panels, bubbles and pills stay the size they are in English. OS fallback fonts had made them about 25% taller, and one line could mix typefaces. French and Italian keep the game's font.
- **Head guides in the tutorial only** (requested by Jerry): the key guides over Polly's and Rick's heads ("WASD · Space jump · E act") now show only in Getting Started. They used to show for the first 20 seconds of every level. Feedback bubbles ("why that didn't work") still show everywhere.
- Fixed: an Arabic line with a lam-alef ligature inside rich-text tags crashed the reordering.
- Autosave messages name the room by its title ("Autosave: 2 · Selecting and moving") instead of its internal id.
- Fixed: the cat's eyes (`CatEyes`) could throw a null error if `LateUpdate` ran before `Start`.
- 8 new tests; 117 in all.

## v0.32.0, 2026-12-14: no see-through guides; parts lock on arrival
Requested by Jerry: remove the transparent guides from every interactive part. Parts that go to one fixed place lock as soon as they get there; parts that keep moving lose their guide and nothing more.
- **No guides drawn anywhere:** slot ghosts (every department and the tutorial), Animation's key-pose ghosts and the onion skins of your own keys. The targets still exist, unseen (`Slot.ShowGuides` turns them back on for debugging).
- **Lock on arrival:** a part of a locking slot that reaches its pose while being moved snaps exactly into place, ends the operation (nothing to confirm) and locks. Two-part slots (Rigging's Leg and Foreleg) lock each bone as it arrives.
- **Keep moving:** Modeling's tail column (a stepping stone first), Rigging's whip (it fetches Polly again) and Animation's keyed objects never lock.
- **Undo** lets go of parts that locked since the autosave and puts them back, so a room can't get stuck.
- **Hints** describe where parts go instead of pointing at ghosts (e.g. "the middle of the gap", "flush against the middle of the mezzanine", "it locks when it's flat"). The "almost!" readout and the assistant's snap still work.
- **Getting Started:** the practice cube's target moved to the far corner by the cat, which you find by pushing it as far as it goes, instead of an unmarked spot.
- 4 new tests; 109 in all.

## v0.31.0, 2026-12-14: The Tower, Lighting's finale
Requested after v0.30: "build a tall shaft", then "a final level, built within a towering vertical shaft, like the end-stage encounters of games built around circular formations", to sit in the Lighting level.
- **New fifth Lighting room, "The Tower" (finale):** a round 13 m shaft after Golden Hour, its wall open toward the camera. You climb it floor by floor, one craft per floor, and publish from the roof. The publish pad and a cat moved up there from Golden Hour.
  - **Modeling floor:** Polly slides a crate into its ghost. Rick climbs it to the mezzanine (3 m) and shows Polly a hidden step.
  - **Rigging floor:** the ramp bone has no weights until Polly stands on its pin. Rick poses it to 30° and it reaches the gallery (6 m).
  - **Lighting floor:** six light-only ledges spiral round the wall, 22° apart and 1 m higher each. Rick goes first: Polly, back on the floor, slides a **work light** along its rail to keep the next ledges under him lit. From the roof, Rick turns a ring that swings the **hanging pendant** round the shaft, ledge by ledge, for Polly. Nobody can steer a light from a ledge.
- **Tested:** the whole climb, played by both artists (crate, step, pin, ramp, both light-led climbs, out onto the rim). Also: no setting of the two lights lets either artist climb alone (every work-light stop, and every 2.5° of the pendant with it), and neither light is in reach from the gallery or the ledges.
- **Designed by simulation first:** a small script swept lamp heights, angles and cones against both artists' jumps to find a layout where each climb needs the partner to follow along. The game's own lamps then matched the script's lit tables.
- Lighting's deadline is 16:30 (was 13:45). It has a fifth glitch (on a porch by the tower door) and a 22nd treat (out on the rim).
- 2 new tests; 105 in all.

## TongLin: fixes for the v0.27.0 issue list (not yet released)
Commit `94fe5fb`. Fixes issues 1, 3, 4, 5 and 7 from Jerry's test of the visual pass (see DEVLOG 2026-12-08).
- **Art no longer hides the players.** The kit set (tiles, edges, side shading, cat toys), the cat beds / bags / tails and the MEOW-MUNCH billboards now join the camera's see-through list (`Pipeline.Decor`), so `ShotCamera` fades them when they stand between the camera and Polly or Rick, and `CameraTests` checks them like Jerry's own decor. The billboard fades out as one piece instead of leaving a hole. Measured with the same placements as `CameraTests`: art hid a player 74 times in Getting Started and 235 times in Lighting before, 0 after.
- **No grout lines on platforms:** floor tiles are laid flush and have no ink outline (the platform rim keeps its outline).
- **Lighting is easier to read:** lighter vignette (0.45 → 0.30), +0.25 exposure, the dark fog starts at 40 m instead of 24 m, Polly and Rick get more self-light (0.08 → 0.28), parts and set slightly more (0.04 → 0.07). The rooms stay dark.
- **Title screen can't break quietly:** `LevelTitle` checks Jerry's `TitleScreen` members (`_menu`, `Start`, `Update`) up front; if one is renamed it logs an error and shows Jerry's original title screen.
- **Not changed, for Jerry:** issue 2 (the cat tail in Publish) is Jerry's upright 2.5 × 10 m bridge, which covers the same part of the view with the kit switched off. Issue 6 (`Bone.mat` / `Ghost.mat` always modified) comes from `Kit.Mat` writing `_SrcBlend = SrcAlpha`, which Unity 6's URP rewrites to `One`; no runtime script edits material assets.

## v0.30.0, 2026-12-13: room shapes and the assistant's verbs
Requested after v0.29: more varied room shapes, and things to do for the artist without tools.
- **Room shapes:** every department room gets a side area that changes its floor plan (`Kit.Wing`, decks split around holes):
| Department | Room 1 | Room 2 | Room 3 | Room 4 |
|---|---|---|---|---|
| Modeling | raised balcony (2.2 m, Rick only) | sunken bay | L-shaped deck | lookout off the review deck |
| Rigging | two-step terrace (Polly can climb) | yard with a hole and a strip round it | sunken bay off the landing | steps up to a nap shelf |
| Animation | raised terrace | sunken bay | L-shaped deck | crest above the ridge |
| Lighting | L-shaped deck | sunken bay | set with a pit and an outside strip | sunken bay in front of the stage |
| Rendering | raised terrace | sunken bay | off-stage wing (somewhere to stay out of shot) | L-shaped deck |

  Each shape stays well clear of the gaps and goal ledges (Rick jumps about 5.7 m flat, Polly about 3 m), so no puzzle gets a shortcut. The runtime air walls handle the new edges.
- **The assistant's verbs**, for whoever has no tools (Modeling: Rick, Rigging: Polly; elsewhere, whoever is free):
  - **Snap** (`Slot.TrySnap`): when your partner has a part "almost" in its ghost, press act within 3.2 m to snap it home. The HUD tells the operator "almost! Rick: act to snap it".
  - **Fix glitches** (new `Glitch`): each room has a flickering, department-themed file glitch, usually out in its new side area: stray vertices, a flipped joint, a jittery key, a light leak or a render firefly. Walk up and press act: **+10 s** on the deadline (`Stage.AddBonus`). Where one artist has no tools, only that artist can fix them; the other is told whose job it is.
- Banter, first-room tips and the controls card introduce the assistant role. The end card counts glitches fixed and parts snapped.
- **Tests:** `AssistTests` (8 new): every room has a side area with a glitch, who can fix, the time bonus, snap (and not too early), Rick-only balcony, climbing out of a bay, Polly's terrace, the strip round the hole. 103 in all.

## v0.29.0, 2026-12-13: producer review: feedback, communication, goals and art
A second review, from a producer's and lead designer's point of view: [docs/PRODUCER_REVIEW.md](docs/PRODUCER_REVIEW.md) (EN + zh), findings PR1–PR10.
- **Hint ladders** (PR1): in 7 later rooms the first tip was the full solution. Tip 1 now nudges, tip 2 gives the key insight, tip 3 solves. The tutorial's last tip now describes crash recovery and treats. Scenes rebuilt.
- **Warmer / colder ghosts** (PR2, `Slot`): while a part is operated, its ghost warms from cream to mint as it nears the target and pulses when it's almost there. The HUD adds "almost!".
- **Pings** (PR3, new `Ping`): Polly Q, Rick / or Right Ctrl, pad RB. Marks the part, button, publish pad or treat you face (or the floor ahead) with a diamond in your colour for 4 s. The tag sits on the screen edge when the spot is off screen.
- **Client rating** (PR4): 1–3 paws per delivery (delivered · on time · every treat), best kept (`Progress.Rating`). Shown on the publish card, the chapter list and the end card (out of 15).
- **Longer publish hold** (PR5): 3 s → 4.5 s, so the rating can be read.
- **Calm set dressing** (PR7, `KitSkin.CalmDecor`): rugs, toys and cushions take one calm department tone, not the kit palette's blue and coral, which mean "Rick is operating" and "you can use this".
- **Blender treat token** (PR8): `Blender/make_treat.py` (headless) builds a gold coin stamped with the MEOW-MUNCH paw → `Assets/Art/Props/Treat/Resources/TreatToken.fbx`. `Treat` uses it with an ink hull; the primitive fish stays as a fallback.
- **Banter keeps clear of the centre card** (PR9, `Hud.CardRect`).
- **Tests:** `ProducerTests` (8 new), 95 in all.

## v0.28.0, 2026-12-13: benchmark review: readability, fairness, story and content
A review against commercially successful co-op puzzle-adventure games (It Takes Two, Split Fiction, Portal 2 co-op, Unravel Two, Pico Park, Biped, We Were Here, Pode), from a player's and a developer's point of view: [docs/BENCHMARK_REVIEW.md](docs/BENCHMARK_REVIEW.md). Each finding is fixed below or listed as open.
- **Room intro and survey camera** (`ShotCamera`): the first time the artists walk into a room, the shot widens for 3.2 s (5.2 s in a department's first room) to take in its goals (ghosts, probes, checkpoints, the publish pad). **Hold C (pad Y)** to frame the whole room.
- **Hints on request** (`Guide`): hints 2 and 3 no longer appear by themselves. A pulsing "hint ready · H" badge shows when one is available; **H (pad LB)** reveals it. With no hint waiting, H still hides or shows the panel. Settings: *Hints: on request / automatic*.
- **Deadline modes** (`Stage`, `Session`):
  - **Studio** (default): missing the deadline "crashes" Blender, recovers the autosave (like undo) and grants +2:00, with a "Crash recovered" card.
  - **Relaxed:** no time limit (the story clock still runs).
  - **Crunch:** the original rule, where the whole department starts over.
- **Banter** (`Banter`): Polly and Rick talk in speech bubbles when a department opens, when each room is solved, when the kitten first appears, when time runs short, after a fall, on a high five and on publishing. Settings: *Chatter on/off*.
- **Treats** (`Treat`):
  - 21 golden MEOW-MUNCH treats, one in every room plus one in practice, off the main path: over voids, on top of Rick-only jumps, on a half-posed spine, above light-only tiles.
  - Saved per department and shown on the HUD, the chapter list and the end card.
  - A found treat sends a visiting kitten off to eat it and delays the next visit by 35 s (`Kitten.Treat`).
- **High five** (`ToolBelt`): stand side by side and both press act. Pressing act alone next to your partner invites one.
- **End card** (`EndCard`): after Rendering is published, the title screen first shows *your commercial* (the final frame exactly as composed, captured by the film camera when the render finishes, without Rick or gizmo lines), the night in numbers and the credits.
- **Fixes:**
  - Issue 6: `Kit.Mat` writes `BlendMode.One` (URP 17 rewrote `SrcAlpha` on every load, dirtying `Ghost.mat`).
  - Issue 2 checked: the bridge stands upright only until it's posed in Hand-off, which is required before reaching Publish.
- **Build:** the first macOS player build, smoke-tested.
- **Tests:** 10 new tests in `DepthTests` (87 in total). Puzzle tests switch off treats and room intros (`TestRig.Load`); the deadline test pins *crunch* mode.

## v0.27.0, 2026-12-08: air walls
- **Air walls on every edge over the void** (`Avatar.airWalls`): walking off a platform is impossible (you slide along the edge), and a jump off the side of the level stops at the edge. Jumps toward something you could land on (within 6.5 m, up to 3 m higher) still work, drops onto lower floors still work, and seams up to 0.6 m wide can be stepped across. Disappearing floor (unlit Lighting tiles, out-of-frame Rendering tiles) counts as void. A jump that falls short can still fall (safe-spot respawn as before).
- **Fix:** Lighting's Exposure doorway had a 1 m hole under the door (floor ended at z 30, the next began at 31); the floor now runs under it.
- **Tests:** 6 new air-wall sweeps (77 in total): in every room of every department, artists run straight at up to 36 edges and jump at up to 12 outer edges, and nobody may fall. Shortcut tests that proved a jump impossible by checking for a fall now check that the target isn't reached.

## v0.26.0, 2026-12-01: the kitten
- **New mechanic: the kitten.** The commercial's star (TongLin's dark grey cat model) wanders into the file and makes mischief in rooms 1–3 of every department:
  - **Nap:** curls up on a part; nobody can select it until the kitten is shooed.
  - **Pounce** (Rigging onwards): rides on an artist's head; that artist is slow and can't jump. Only the partner can shoo it off.
  - **Shoo:** walk up and press act (act shoos before it selects). It also leaves by itself, and undo, falls and the deadline send it away, so it can never lock a room.
  - Telegraphed with a puff, a meow and a "!"; "zzz" while it naps; the camera keeps it in frame; the HUD, prompts and controls card explain it.
  - Visits get more frequent through the game (45–60 s apart in Modeling, 28–42 s in Rendering). Room 0 of each department stays kitten-free.
- **Deadlines** +45 s per department (10:45 / 11:45 / 13:45 / 13:45 / 13:45).
- **Sound:** two new synthesized cues, a meow and a shoo.
- **Tests:** 12 new kitten tests (71 in total), including a soak run with frequent visits in every kitten room of every department.

## v0.25.1, 2026-12-01: clean platform tops
- **Removed** the coral/mint move-direction strips (one strip, or two crossing) from the top of every movable platform. The selection highlight, the "E · move" prompt and the operator colour already show what can be moved.

## v0.25.0, 2026-12-01: set dressing (iteration 4)
- **Floors:** a halftone-dot floor print on every walkable floor (a UV-tiled decal; the texture is generated by the level builder).
- **Undersides:** stepped tiers under platforms, skipped where another slab sits below.
- **Props:** department-themed floating props with ambient bob and spin (`Decor`):
  - Modeling: pencils, clay, gizmos.
  - Rigging: bones, control rings.
  - Animation: film strips, keyframes.
  - Lighting: lamp stands.
  - Rendering: reels, cans, clapperboards.
- **Puzzles and camera:** no dressing has colliders, so puzzles are unchanged. The camera fades dressing that would hide a player, and `CameraTests` checks dressing too.
- **Fix:** dressing objects are prefixed `Decor_`, so a decorative "Can" no longer shadows the real one.
- **Docs:** `QUALITY.md` adds "where this leaves the game": the remaining gaps that need people (playtests, hand-made art and audio).
- **Tests:** 59.

## v0.24.0, 2026-12-01: title screen, chapters, pause, saved progress (iteration 3)
- **`00_Title`** (build index 0): the file's name over the drifting poster. Continue, New game, Chapters, Settings, Quit.
- **Chapter select:** unlocks in order; finished chapters show a paw and the best delivery clock. Shift+U unlocks all.
- **`PauseMenu`** (Esc / Start): freezes the world and the clock. Resume, undo, restart, controls, settings (volumes, mute), title.
- **`Progress`:** saved chapters, best times and volumes (PlayerPrefs). Tests use a separate prefix.
- **`Transition`:** a plum fade with a spinning paw for every scene change. After Rendering the game returns to the title.
- **`MenuUi`:** shared menus for keyboard, gamepad and mouse.
- **Fixes:**
  - The last-department check now uses scene paths.
  - Statics reset at the start of play (the project disables domain reload).
  - The departments never start frozen.
- **Tests:** 59 (new `MetaTests`).

## v0.23.0, 2026-12-01: sound and feedback (iteration 2)
- **`Sfx`:** 18 synthesised sound effects (no audio files), in one pentatonic key, for:
  - jump and land;
  - select, confirm and cancel;
  - the "why it didn't work" bubble;
  - switch, keyframe, timeline and render;
  - snap, unlock and undo;
  - fall and hint;
  - the deadline tick;
  - publish and fail.
- **`Music`:** a generated loop per department (pad, arpeggio, bass) with its own key, tempo and progression. It fades out on publish or fail. **M** mutes, **-** and **=** set the volume.
- **`Fx`:** pooled particle bursts:
  - a snap sparkle when any deliverable completes;
  - landing dust;
  - a fall puff;
  - publish confetti.
- **Tests:** 55 (new `FeelTests`: every cue audible and unclipped, music loops in every department, hooks fire).

## v0.22.0, 2026-12-01: harder puzzles: a review room in every department (iteration 1)
- **Five new rooms**, each chaining its department's mechanics into one multi-step co-op puzzle with forced ordering:
  - **Turnaround** (Modeling)
  - **Pounce** (Rigging)
  - **Cycle** (Animation)
  - **Golden Hour** (Lighting)
  - **Turntable** (Rendering)
- **Every room has two kinds of test:** its full solution played through in a test, and its shortcuts and traps checked. Golden Hour gets a full sweep of lamp positions and aims; Turntable a sweep of clip and frame settings.
- **Kit additions:**
  - `HideUntilShown` (hide an existing tool until a switch shows it);
  - rails along z for lamps and cameras;
  - remote-operated cameras (long reach).
- **Tests:** `TestRig` gained `DriveUntil` and `Land`.
- **Deadlines:** raised to 10–13 minutes per department.
- **New `docs/QUALITY.md`** (EN + zh): the benchmark checklist, scores and iteration log.
- **Tests:** 52.

## v0.21.0, 2026-12-01: reach to the nearest surface; operator colours
- **Fixed (reported):** in Getting Started, Rick stood right next to the raised bridge and was told to get closer. Reach used to be measured to an object's pivot (the bridge's hinge at one end). Now it's measured to the nearest part of the object (`Selectable.NearestPoint` / `InReach`), everywhere.
  - Reach-0 bones are still only posable through their control.
  - Guide text no longer says "walk to the joint".
- **Clearer "why it didn't work":** it says how much closer to go, or that the object is too high or too low.
- **New:** a controlled object turns its operator's colour, orange for Polly and blue for Rick.
  - Each part's previous colour is restored exactly on confirm, cancel or undo.
  - Ink outlines are unchanged.
  - Instant buttons keep their own colours.
- **Tests:** 43 (the reported spots around the bridge, control-only bones, operator colours).

## v0.20.0, 2026-11-30: everything in the poster's style
- **Palette re-themed** from the MEOW-MUNCH poster backdrop (plum, lavender, cream, coral, plus mint and butter). Blender's layout stays; its greys are gone. Polly's orange and Rick's blue stay.
- **Ink outlines** (`InkOutline`) on solid set pieces, like the characters' outlines:
  - constant thickness while scaling or extruding;
  - hidden whenever the piece is hidden or shown as a ghost.
- **Props:** no more near-black lamps, buttons or cameras (now plum with coral and cream), lime markers became mint, and flat discs get rims. Coloured materials have a little self-light, as in TongLin's level dressing.
- **Light:** a warm print light and a warm-neutral fill, so cream tops read as cream.
- **Interface:**
  - rounded plum cards and pills (`UiSkin`);
  - a coral current-tab and paw-print progress pips;
  - a clock and frame in pills;
  - sticker-style name tags and prompts, and butter-yellow "why it didn't work" bubbles;
  - a title card with a coral rim and paws, and a themed controls card;
  - bigger text;
  - the title card draws above the prompts.
- **Fixed washed-out UI colours:** the project renders in linear colour space, and IMGUI was gamma-encoding the UI colours (plum #21162E showed as #6C5B7B; the old grey UI was too light for the same reason).
- **Docs:** GAME_DESIGN Interface and Look sections, before/after images.
- **Tests:** 40/40.

## v0.19.0, 2026-11-30: fix PLAYTEST #2 (stranded behind a finished part)
- **Falls return you to safe footing:** the place you last stood on solid ground that doesn't move by itself (static, or a finished and locked part), checked to still exist. The room start is only a fallback. Any teleport forgets the old footing.
- **Undo really undoes:** deliverables finished since the autosave (`Slot`, `KeyCheck`, via the new `IReopenable`) are reopened, unlocked and restored, and their powered targets switch back. Parts finished before the autosave stay finished.
- The status bar tells a fallen artist that Ctrl+Z / Backspace undoes the room.
- The spine barrier no longer latches, so it comes back if undo reopens the spine.
- **Tests:** 40 (3 new for PLAYTEST #2 and undo).

## v0.18.0, 2026-11-30: spine shortcut closed, camera tested in every room
- **Rigging ▸ Spine:** jumping off a half-posed spine into the Leg room (the route behind PLAYTEST #1) is blocked.
  - A see-through barrier (`Kit.Barrier`) at the far edge clears only when the spine matches its ghost.
  - The room's guide text explains it.
- **Camera tests for every room:** `CameraTests` runs one sweep per department (6 tests).
  - It samples walkable spots on a 2 m grid in every room and pairs each with the farthest spots the 17 m leash allows in 8 directions, including spots in neighbouring rooms.
  - With Polly and Rick both ways round, it checks that both are fully on screen, clear of the HUD bars and not hidden behind un-faded geometry.
  - That's about 18,400 placements, all passing.
  - A deliberately broken camera fails it with exact positions.
- `ShotCamera.SnapNow()` jumps straight to the settled framing (used by the sweep).
- The PLAYTEST #1 replay test now checks that the shortcut is blocked at three part-poses and that the intended solution still works.
- **Tests:** 37.
- **Includes TongLin's work** (entry below): the cat model, coloured levels, poster backdrop and publish celebration.

## TongLin: the cat, coloured levels, poster backdrop and the publish celebration (released in v0.18.0)
- **The MEOW-MUNCH cat** from TongLin's sketch (`Assets/Art/Props/Cat`): a slim grey cat with almond amber eyes, a pale ruff and pale toe tips, built as one smooth body skinned to a 27-bone skeleton (spine, neck, head, ears, three joints per leg, six tail bones), ready for animation.
  - `CatSkin` swaps the kit's placeholder cats for it at runtime; in Modeling it shows as a grey clay blockout. Its eyes still glow when the Lighting shot is approved.
- **Coloured grey boxes** (`LevelDressing`, runtime only): walkable tops cream, sides lavender, dark details plum, operable objects coral pink. A little self-light keeps the colours readable, except on the Lighting set. Polly, Rick and the cat get the same lift so they don't look dull.
- **Poster backdrop** (`LevelBackdrop`): the dark grid under the levels becomes a flat MEOW-MUNCH poster (plum stripes, halftone, paw prints, fish bones, sparkles), with trails of paw prints walking across it.
  - The cat walks through the background, more finished in each department: clay in Modeling, see-through with blue bones in Rigging, in colour but stepped in Animation, a dark shape with glowing eyes in Lighting, and the finished cat (smooth, often, stopping to look at you) in Rendering.
- **Publish celebration** (`Celebration`): when a department is published, Polly and Rick turn to the camera and hop with their arms up, high-five (with a sparkle), and confetti with little paws bursts over them. Rendering gets a longer finale. Preview it in Play mode with *Tools > Characters > Preview Celebration*.
- Nothing in `Assets/Pipeline` was changed: all of it is applied at runtime, so *Pipeline > Build Departments* still regenerates the levels.

## v0.17.0, 2026-11-30: camera fix for PLAYTEST #1, plus TongLin's characters
- **Includes TongLin's work** (previously unreleased): Polly and Rick models, procedural animation and the playtest log (entry below).
- **Fixed PLAYTEST #1:** both artists could leave the screen and the room couldn't be continued.
  - **Cause:** the camera was orthographic (inherited from the 2D project template), so zoom-to-fit never worked.
  - The camera is now perspective, and its zoom is computed from the real frustum, including depth.
  - It frames both rooms when the artists split up.
  - Objects that hide an artist are drawn shadows-only.
  - Scenes rebuilt.
- **Tests:** 32 (new: the PLAYTEST #1 replay, and a perspective-camera check for every department).

## TongLin: character models, animation and playtest notes (released in v0.17.0)
- **Polly and Rick models** from TongLin's sketches, with a black outline (`Assets/Art/Characters`). See [docs/CHARACTERS.md](docs/CHARACTERS.md).
- **Hooked up without touching the Pipeline code or scenes:**
  - `CharacterSkins` attaches the models at runtime and hides the placeholder props.
  - An editor preview shows them in edit mode without saving them into the scenes.
- **Procedural animation** (`PollyAnimator`, `RickAnimator`): idle, walk, jump, facial expressions and skill effects. Polly's skill is a spinning pencil, an orange beam and symbols; Rick's is a flashing blue light bulb and symbols.
- **Playtest log:** [docs/PLAYTEST.md](docs/PLAYTEST.md) records issues found while playing, with the first one reported.

## v0.16.0, 2026-11-29: Getting Started tutorial and in-game guidance
- **Department 0, Getting Started** (`0_GettingStarted`, first in the build): a practice file with no deadline. Polly holds Grab and Rick holds Rotate. Four rooms:
  - **Moving:** moving and jumping; only Rick reaches the ledge with the door button.
  - **Selecting:** select, drive, confirm and cancel by putting a block into its ghost.
  - **Hand-off:** Polly ferries Rick; Rick lowers a bridge for Polly. You can't operate what you stand on.
  - **Publish:** undo, the deadline and the publish pad.
- **Guidance in every room of every department:**
  - **Room panel:** goal plus tips that escalate after about 40 s and 80 s if unsolved, and show "done" when finished. H toggles it.
  - **Floating prompts:** over usable objects (`E · move`) and over the object being operated (live readout plus drive, confirm and cancel keys).
  - **Name tags** with each artist's keys.
  - **Feedback bubbles** explaining why a press did nothing (wrong artist's tool, standing on it, no weights, already done, nothing in reach).
  - **Controls card:** hold Tab or F1.
- **Fixes:** checkpoints remember each artist once reached, so partners can arrive separately.
- 30 play-mode tests (5 new), all passing.

## v0.15.0, 2026-11-29: Docs for the rebuilt game
- `docs/GAME_DESIGN.md` v4 (+zh-CN) describes the new logic: the department hand-off, modal tools, deliverables and publishing, the characters' mesh/armature traits, fairness and difficulty, the camera, the interface, the look per department, the clock and a code map.
- `docs/LEVEL_DESIGN.md` v2 (+zh-CN) covers all 15 rooms as built: goal, solution and why only co-op works.
- READMEs (EN + zh-CN): the game, controls (undo, reopen), how to run and build, 25 tests, the new layout and the version table.
- `docs/CHARACTERS.md`: in-Blender abilities updated to the new traits.

## v0.14.0, 2026-11-29: Rebuild step 5: Rendering department (all five departments playable)
- **Department 5, Rendering:** only what the render sees is real. Clipped or out-of-frame geometry is culled into ghosts. Polly holds Grab (camera dolly, clip slider, props) and Rick holds Rotate (camera pan, clip dial). Polly is a mesh and shows up in renders; Rick never does. Deliverable: two test renders plus the final frame.
  - **Clip Range:** only geometry inside a 5 m clip window exists. Polly's slider walks the window forward under Rick; then Rick's dial walks it under Polly (the last control moved wins).
  - **Frustum:** diagonal tiles exist only inside the dolly camera's frame. A test proves no single dolly/pan setup frames the whole path, but every neighbouring pair can be framed together, so it's hard but solvable.
  - **Final Frame:** compose the cat, the bowl and the MEOW-MUNCH can in the film camera's safe area, pan onto them, then Polly gets out of the shot. Rick presses Render, and the frame must hold for 4 seconds. If Polly walks in, the render fails.
- **Game flow:** publishing Rendering saves `MEOW-MUNCH_final.blend`, delivers at 08:59 and returns to the start.
- **New systems:** `RenderCam` (in-world camera with drawn frustum), `ClipWindow`, `FramedSurface`, `ReachZone`, `RenderShot`.
- 25 play-mode tests (3 new), all passing.

## v0.13.0, 2026-11-29: Rebuild step 4: Lighting department
- **Department 4, Lighting:** only what a lamp lights is real. Lit tiles are solid; unlit tiles are wireframe ghosts that artists fall through. Polly holds Grab (slides lamps along rails), Rick holds Rotate (aims lamps). Light is blocked by geometry and by Polly (a mesh casts shadows), never by Rick (an armature isn't rendered). Deliverable: the lit shot.
  - **Key Light:** Polly slides the lamp to the end of its rail and Rick aims it, which makes a 12 m bridge real. A test checks that aiming from the wrong rail position can never light the whole bridge.
  - **Exposure:** a door opens only while its sensor is in shadow, so only Polly's shadow works. Rick slips through and switches the lamp off from inside so Polly can follow.
  - **Three-Point:** key, fill and rim must reach the cat at the same time, with Polly out of the key beam. The fill first lights Rick's stair to the rim lamp's ledge, then must turn to the cat, so the stair goes dark.
- **New systems:** `StageLamp` (cone, range, shadow rays, switchable), `LitSurface`, `ShadowSensor`, `LightTarget`. The level is dark.
- 22 play-mode tests (5 new), all passing.

## v0.12.0, 2026-11-29: Rebuild step 3: Animation department
- **Department 3, Animation:** Rick holds Insert Keyframe; Polly holds Grab to pose. Deliverable: the walk's motions, each keyed to its onion-skin ghosts (warm = frame 1, cool = frame 48).
  - **Timeline:** one shared timeline, frames 1–48 at 24 fps, ping-pong playback with a 1-second hold at each end. Buttons in the scene (go to start / play-pause / go to end) can be used by either artist.
  - **Keys:** a keyed object follows the timeline on every frame change. An un-keyed pose is lost on the next frame change, as in Blender. Every key leaves an onion-skin ghost.
  - **Riding:** only playback moves an object with nobody operating it, so it's the only way Polly can ride anything.
  - **Two Keys:** key a carrier across a 10 m void. Rick rides while Polly poses, hops off to key frame 48, then both ride the playback.
  - **Lift and Paw:** two motions whose phases must line up. Keys in the wrong phase are rejected.
  - **Relay:** two paws keyed in opposite phase hand the artists across 18 m.
- **New systems:** `Timeline`, `Animated` (keys, eased interpolation, onion skins), `TimelineButton`, `KeyCheck`. The HUD shows the frame and play state, and undo resets the timeline.
- 17 play-mode tests (6 new), all passing.

## v0.11.0, 2026-11-29: Rebuild step 2: Rigging department
- **Department 2, Rigging:** Rick holds Rotate (posing bones and rig controls). Polly holds no tools; her weight "assigns" bones so they can deform. Deliverable: the cat rig.
  - **Spine:** one bone stands upright; Rick poses it flat to bridge an 8 m void.
  - **Leg:** a thigh and shin chain (the shin follows the thigh) becomes a ramp to a 3 m shelf. The shin is constrained until Polly stands on its weight pin. Rick alone can shortcut from the thigh tip, but Polly needs the full pose.
  - **Tail:** Rick swings the tail remotely through a rig control (copy rotation), carrying Polly across. Her weight on the landing shows islands that only Rick can jump.
- **New systems:** bone chains (`Motion.follow`), `Constraint` (needs weights), control widgets that drive bones, start poses.
- **Fixes:** rest poses initialize on first use (a control could drive a bone before it had started).
- 11 play-mode tests (5 new), all passing.

## v0.10.0, 2026-11-29: Rebuild from scratch, step 1: new core + Modeling department
The old demo and its *Pode*-derived logic (ability glyphs, vines, stone pillars, water layer) are removed. They remain available in v0.9.0. Everything is written new under `Assets/Pipeline`.

- **New core logic, "department hand-off":**
  - Each level is one department of the pipeline, and the department's owner holds its tools.
  - Tools work like Blender's modal transforms: select an object, drive it live with the stick, then press Act to confirm or Jump to cancel.
  - While operating, an artist stands still, can't operate what they stand on, and the other artist has to move through the changing scene.
- **Deliverables:**
  - Every room adds part of the department's real deliverable.
  - A ghost target (slot) checks the pose, snaps it, locks it and shows the part on a preview.
  - A level is published only when the deliverable is complete and both artists stand on the publish pad.
- **Harder rules:**
  - A real per-department deadline: when time runs out, Blender closes without saving and the department restarts.
  - Tighter jumps (Polly 1.25 m, Rick 2.4 m).
  - Puzzles that require the hand-off.
- **Fairer logic:**
  - Undo (Ctrl+Z / Backspace / pad View) returns every unfinished object and both artists to the last autosave, so nothing can soft-lock.
  - Falling reverts only that artist.
- **New camera:**
  - Frames both artists plus the object being operated, and zooms to fit them.
  - Looks ahead in the direction of movement and is clamped to the room.
  - Angle, focus and zoom are all critically damped.
- **New HUD:** a Blender-style top bar (workspace tab per department) and a status bar with live operation readouts (e.g. "Move X +2.00"), deliverable progress and the deadline clock.
- **Department 1, Modeling:**
  - Polly holds Grab, Scale and Extrude; Rick holds nothing.
  - Head: grab the block into its slot.
  - Body: resize it so Rick can reach the wall, where he shows Polly's steps.
  - Tail: extrude a column out of the void; Rick shows the ledge, then the tail is set to its final height from the exit.
- 6 play-mode tests, all passing.

## v0.9.0, 2026-11-29: Final level design
- Added `docs/LEVEL_DESIGN.md` (+ zh-CN), the plan for the official version: a playable prologue, five levels of four rooms each (the fourth is always a deadline run), and an epilogue.
- Every room's puzzle is a real Blender operation of that pipeline stage and visibly finishes part of the commercial. Examples: the default cube, extruding the cat's legs, the Mirror modifier, weight painting the tail, IK spine, inserting keys, the Graph Editor, the walk cycle, shadow catcher, emission eyes, render passes, denoise, tiles, Bind.
- A style concept per level (look, light, shapes, audio, a "postcard moment"). The art goes from grey viewport to full colour, and the music adds one instrument per level.
- A deadline-clock timeline (23:41 → 09:00), optional client sticky-note collectibles, a mechanics and systems table (what the demo already has and what's new), and showcase scope tiers. Tier A (prologue + Level 1 + the finale) is recommended for Dec 15.
- Docs only; the demo is frozen at v0.8.0.

## v0.8.0, 2026-11-29: Demo re-skinned as Polly and Rick in the Blender palette
- Renamed `Character.Stone` / `Character.Sprout` to `Polly` / `Rick` in all code and tests.
- Renamed the demo levels to `Level01_Blockout`, `Level02_NodePools` and `Level03_MeshAndArmature`. The old scenes were removed.
- Added `BlenderTheme`, one palette for the whole game: viewport greys, grid axes, node socket colours, Polly orange `#E87D0D` and Rick blue `#265787`.
- Re-skinned the levels:
  - Solid-shading grey meshes, teal node fluid, floating nodes with headers, blue curves, orange extrude rims.
  - A move gizmo on push blocks and yellow node cables.
  - A Blender floor grid with red and green axes below the level.
  - Placeholders for the cat and a MEOW-MUNCH can at each exit.
- New Blender-style HUD: a header with workspace tabs (the levels) and a status bar with autosave and "Saved" reports plus controls.
- All 12 play-mode tests pass. The new look hasn't been checked in screenshots yet.
- This is the last change to the demo. From here, work moves to the final levels (`docs/LEVEL_DESIGN.md`).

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
