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
| 3 | Environment | 2 | 2 | Poster backdrop and outlined blocks, but large empty flat floors and no set dressing. |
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

### Next iterations (planned, lowest scores first)
- **Audio:** sound effects for every action; per-department music beds.
- **Flow and meta:** title screen, chapter select, pause menu, saved progress and fade transitions.
- **Game feel:** particles for snapping, landing, publishing and failing; screen feedback.
- **Environment:** set dressing per department; depth and ambient motion.
