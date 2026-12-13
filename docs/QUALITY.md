# Quality benchmark

**English** | [中文](QUALITY.zh-CN.md)

How the game measures up against commercially released co-op puzzle-adventure games, and what each iteration changed. Commercial games are used here as a **quality bar only**. Their mechanics, levels and look are not copied; the project dropped its earlier *Pode*-derived design on purpose.

## What the benchmark games share
Released co-op puzzle-adventure games share a set of qualities. These are what this checklist scores:

1. **Puzzle design:** each room teaches one idea, then later rooms combine ideas, and each chapter ends with a harder room that needs everything. Solutions come with an "aha". Nothing can be skipped.
2. **Co-op interdependence:** neither player can progress alone; both are busy most of the time.
3. **Environment:** readable spaces with landmarks, set dressing, depth and ambient motion; each chapter has its own mood.
4. **Characters:** appealing silhouettes, expressive animation, feedback on every action.
5. **UI and onboarding:** minimal, readable, in the game's style; teaches by doing.
6. **Game feel:** responsive controls, visual and audio feedback ("juice") on every action.
7. **Camera:** always shows both players and what matters.
8. **Flow and meta:** title screen, chapter select, pause, restart, saved progress, settings, transitions.
9. **Robustness:** no soft-locks, no sequence breaks, no crashes.
10. **Audio:** sound effects for every action, music per chapter.

## Scores
Scale: 1 = missing, 3 = solid prototype, 5 = commercial quality. Scores are my own estimates from automated tests and screenshots. **No human playtest has scored them yet.**

| # | Area | Before iteration 1 | After iteration 1 | Notes |
|---|---|---|---|---|
| 1 | Puzzle design | 3 | 3.5 | 20 rooms; every department now ends in a review room with forced ordering. Every intended solution plays through, and every known shortcut fails, in tests. |
| 2 | Co-op interdependence | 4 | 4 | Every room needs both players; tools are split per department. |
| 3 | Environment | 2 | 3 | v0.25: halftone floor print, stepped undersides, department-themed floating props with ambient motion. Still primitive shapes, not hand-modelled sets. |
| 4 | Characters | 3 | 3 | TongLin's models with procedural animation and expressions. |
| 5 | UI and onboarding | 3 | 3 | Themed HUD, tutorial, room hints, prompts, explanations. Drawn with Unity's immediate-mode GUI (IMGUI). |
| 6 | Game feel | 2 | 3 | v0.23: a sound and particles for every action; operator colours; hover glow. |
| 7 | Camera | 3.5 | 3.5 | Always frames both players (swept across about 18,000 positions); occluders fade. |
| 8 | Flow and meta | 1.5 | 3.5 | v0.24: title screen, chapter select with unlocks and best times, pause menu, saved progress and settings, fade transitions. |
| 9 | Robustness | 4 | 4 | 52 tests; undo can reset any room; falls return to safe footing. |
| 10 | Audio | 0 | 2.5 | v0.23: synthesised sound effects for every action and a music loop per department. Measured, not yet listened to by a person. |

## Iteration log

### Iteration 1 (v0.22.0): harder puzzles
- **Review rooms:** added one to every department, each chaining that department's mechanics:
  - **Turnaround** (Modeling): five dependent steps across three tools and two switches.
  - **Pounce** (Rigging): whip → weight pin → femur → tibia, in a forced order.
  - **Cycle** (Animation): two objects in opposite phase, keyed from a perch, because nobody can key what they stand on.
  - **Golden Hour** (Lighting): one rail lamp is sent ahead and turned back once per half; then a shadow-held door.
  - **Turntable** (Rendering): every tile needs the clip range *and* the camera frame, so each step takes two operations.
- **Self-testing found and fixed four design flaws before release:**
  - **Golden Hour:** the second half's sun ended up out of reach from the terrace.
  - **Golden Hour:** a longer rail let one setting light the whole bridge, which was a bypass.
  - **Cycle:** from the perch, the stride was always targeted instead of the hoist.
  - **Turntable:** the clip window could cover three tiles at once.
- **Deadlines** were raised to 10–13 minutes per department, to fit the extra room.

### Iteration 2 (v0.23.0): sound and feedback
- 18 synthesised sound effects, all in one pentatonic key, hooked to every gameplay event.
- A generated music loop per department with its own mood; fades on publish or fail; a deadline tick in the last minute.
- Particle feedback: snap sparkle, landing dust, fall puff, publish confetti.
- **Self-test:**
  - every cue is audible and unclipped;
  - every department's music loops with sane level and no DC offset;
  - gameplay hooks fire;
  - spectrograms checked for structure and noise.
- Nobody has listened to it yet.

### Iteration 3 (v0.24.0): the game around the levels
- **Title screen:** continue, new game, chapter select (unlocks and best delivery times), settings, quit.
- **Pause menu** that freezes the world and the deadline.
- **Saved progress and volumes.**
- **Fade transitions;** the game returns to the title after the last department.
- **Self-test found:**
  - The "last department" check broke under Unity's test runner (it appends a scene to the build). It now checks scene paths.
  - With domain reload disabled, statics (like the test save prefix) survived between play sessions. They now reset at the start of every session.
  - The title's poster texture was washed out by IMGUI in linear space, so it's now tinted to match the game.

### Iteration 4 (v0.25.0): set dressing
- **Floors:** a halftone-dot print (like the poster's dots) on every walkable floor, so floors no longer read as blank planes.
- **Undersides:** stepped tiers under each platform, so platforms read as solid pieces of the set.
- **Props:** department-themed, floating at the edges of every room with a slow bob and spin.
  - Modeling: pencils, clay, gizmo arrows.
  - Rigging: bones, control rings.
  - Animation: film strips, keyframe diamonds.
  - Lighting: lamp stands.
  - Rendering: reels, cans, clapperboards.
- **Puzzles and camera unchanged:** none of the dressing has colliders. The camera fades dressing that would hide a player, and the camera sweep test now checks dressing as well.
- **Self-test found:**
  - A decorative can named "Can" shadowed the real MEOW-MUNCH can that Final Frame looks up by name. All dressing is now prefixed `Decor_`.
  - The first floor print didn't tile (a per-renderer tiling override was ignored), so each decal now has its own UV-scaled mesh.

### Iteration 5 (TongLin): visual pass
Following Isaac's visual advice: build the sets first, one colour per department, a modular kit from Blender scripts, a post-processing mood per department, and before/after screenshots. Everything below runs at runtime on top of Jerry's generated levels, so `Pipeline > Build Departments` can still regenerate them. **K** in Play switches the whole new look off and on for comparison.

- **Modular kit from Blender scripts** (`Blender/make_kit.py`, run headless): floor tiles, edges and corners on a 1 m grid, cat beds, food bags, a cat tail, toys and department props, exported as FBX (Y up, −Z forward, transforms applied). Each face is coloured from a 16-colour palette texture per department.
- **One colour per department:** Getting Started lavender, Modeling sage green, Rigging periwinkle, Animation butter, Lighting cream, Rendering mint. Coral now only means "you can operate this".
- **Cat-themed parts:** floating and operated platforms become cat beds (round, donut, box, basket, pillow); small blocks on the floor become food bags; bridges become cat tails. Colliders, selection glow and operator tint are unchanged.
- **Mood:** a post-processing volume per department (vignette, light bloom, colour grade), a real sun with soft shadows (the scenes started from the 2D template and had none), a calmer backdrop and soft fog.
- **Small interactions:** the MEOW-MUNCH logo on the doors you can hide (letters hop; a 3D paw cut from the cat model swats the board and the letters fly at the camera); paw rugs that burst into glowing dots when stepped on and land somewhere else.
- **Department-clear interlude:** stripe wipe, Polly and Rick close-ups (renders of the in-game models, posed by `Tools/MEOW-MUNCH/Render Interlude Portraits`), a duo shot with "CLEAR! / NEXT", then a wipe into the next level. It draws over the scene fade without changing `Transition`.
- **Title screen:** a small 3D cat island with Polly and Rick idling, drifting cat beds and props, the logo dropping in letter by letter, and Jerry's menu (unchanged) on the right.
- **Self-test found:** post-processing had no effect because the URP renderer had no post-process data; wide shots showed no shadows past the 50 m shadow distance; ink outlines blackened thin decorations; the paw was hidden by the close game camera, so the camera now pulls back during the swat.
- **Effect on scores (own estimate):** Environment 3 → 3.5, Characters 3 → 3.5.

| Department | Before | After |
|---|---|---|
| Getting Started | ![](screenshots/before_0_GettingStarted.png) | ![](screenshots/after_0_GettingStarted.png) |
| Modeling | ![](screenshots/before_1_Modeling.png) | ![](screenshots/after_1_Modeling.png) |
| Rigging | ![](screenshots/before_2_Rigging.png) | ![](screenshots/after_2_Rigging.png) |
| Animation | ![](screenshots/before_3_Animation.png) | ![](screenshots/after_3_Animation.png) |
| Lighting | ![](screenshots/before_4_Lighting.png) | ![](screenshots/after_4_Lighting.png) |
| Rendering | ![](screenshots/before_5_Rendering.png) | ![](screenshots/after_5_Rendering.png) |
| Title screen | ![](screenshots/title_before.png) | ![](screenshots/title_after.png) |

Close-ups of the cat parts are in `screenshots/parts_*.png`; the interlude is in [`screenshots/interlude.png`](screenshots/interlude.png).

### Iteration 6 (v0.28.0): benchmark review
A full review against commercially successful co-op games, from a player's and a developer's point of view, is in [BENCHMARK_REVIEW.md](BENCHMARK_REVIEW.md). What it changed:
- **Readability:** a room intro shows each room's goal, and holding C surveys the room.
- **Onboarding:** hints wait to be asked for.
- **Fairness:** the deadline recovers the autosave by default (relaxed and crunch modes in Settings).
- **Story:** Polly and Rick talk.
- **Content:** 21 treats that also keep the kitten away.
- **Co-op expression:** high fives.
- **Payoff:** an end card with the players' own final frame, stats and credits.
- **Robustness:** the first player build (macOS), with a `-smoke` self-tour.

Effect on scores (own estimate): Puzzle design 3.5 → 3.5 (rooms unchanged), UI and onboarding 3 → 3.5, Camera 3.5 → 4, Flow and meta 3.5 → 4, Robustness 4 → 4.5. Story delivery, which the table doesn't score, goes from none to banter plus an ending.

### Iteration 7 (v0.29.0): producer review
Review: [PRODUCER_REVIEW.md](PRODUCER_REVIEW.md).
- **Guidance:** hint ladders that nudge before they solve.
- **Feedback:** ghosts warm up as a part gets close.
- **Communication:** pings.
- **Goals:** a client rating of 1–3 paws per delivery.
- **Readability:** decor no longer uses the gameplay colours, and the treat is a token made in Blender.

Effect on scores (own estimate): UI and onboarding 3.5 → 4, Flow and meta 4 → 4.5. Puzzle design stays at 3.5 until the rooms get more varied shapes and the artist without tools gets a second verb.

### Iteration 8 (v0.30.0): room shapes and the assistant
- Every department room has its own side area, and the assistant has two verbs: snapping a partner's almost-matched part home, and fixing file glitches.
- This closes the two structural items left open by the producer review.

Effect on scores (own estimate): Puzzle design 3.5 → 4. The rooms now differ in shape, and in Modeling and Rigging both players have something to do at all times.

## Where this leaves the game
After four iterations every area scores at least 2.5; puzzle design, co-op and robustness are the strongest. What still separates it from a commercially released co-op puzzle game can't be closed by more automated iteration:
- **Human playtesting.** Difficulty, hint timing, deadlines and whether puzzles feel fair can only be judged by players. TongLin's two playtest reports found real bugs that 40+ tests had missed.
- **Hand-made art.** The sets are flat-shaded primitives with outlines. Commercial games have modelled, textured environments and hand-keyed character animation.
- **Real audio.** The sound is synthesised placeholder quality and hasn't been heard by a person yet. Commercial games have composed music and designed sound.
- **Story delivery.** The story lives in the clock, hints and title cards; there are no cutscenes or character moments.
- **Platform polish.** Builds, resolution and controller support across devices, accessibility options (key rebinding, colourblind-safe cues, text size).

Recommended next steps: a structured playtest with 3–5 pairs using `docs/PLAYTEST.md`, then tune from what they report.

### Next iterations (planned, lowest scores first)
- **Audio:** sound effects for every action; per-department music beds.
- **Flow and meta:** title screen, chapter select, pause menu, saved progress and fade transitions.
- **Game feel:** particles for snapping, landing, publishing and failing; screen feedback.
- **Environment:** set dressing per department; depth and ambient motion.
