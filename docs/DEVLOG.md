# Development log

A running diary of the project: what we did, why, what went wrong and what's next. The newest entry is at the top. Each entry names the version it produced (see [CHANGELOG.md](../CHANGELOG.md)).

**How to add an entry:** copy the template, fill it in, and commit it together with the work it describes.

```markdown
## YYYY-MM-DD: short title  (vX.Y.Z)
**Who:** …
**Did:** …
**Decided:** … (and why)
**Problems:** …
**Next:** …
```

---

## 2026-12-14: Props from TongLin's sketches (unreleased)
**Who:** TongLin (with Claude)
**Did:** Drew sketches for the operated props and had them modelled by a Blender script (`Blender/make_props.py`): the scalable "Meow" box, Rick's bones (a cone with joint balls, the spine in four vertebrae), Polly's weight plate, the publish stage (a frame of bones with pencils behind it) and the rig control as Blender's rotate gizmo. `KitSkin` swaps them in at runtime.
**Decided:** a palette of their own, so the kit's department textures don't change. Tape and drawings on the box are re-sized every frame so they don't stretch when Polly scales or extrudes it. The gizmo's rings get no ink hull (a scaled hull pulls thin rings off-centre).
**Problems:** not run in Unity yet.
**Next:** check in Play mode (decals on the right faces, pencils on the floor behind each publish pad).

| TongLin's sketches | Modelled by `make_props.py` |
|:---:|:---:|
| ![TongLin's prop sketches](art/prop-sketches.jpg) | ![The props rendered in Blender](../Blender/previews/props.png) |

**Later (2026-12-15):** the first look in the game found the depth reversed (the pencils stood in front of the publish pad); fixed by mirroring Blender Y on export. The rotate gizmo is the sketch's red and blue rings.

## 2026-12-14: Release of the playtest fixes (v0.34.0)
**Who:** Jerry (with Claude)
**Did:** Pulled TongLin's playtest fixes, re-cut the fonts for their new texts, ran the whole suite (129 tests) and released it.
**Problems:** one new test compared colours exactly and failed on rounding; fixed in the test.
**Next:** PLAYTEST #14 (Relay, paw B's frame-1 key) is still open. Build new test versions when they're needed; the zips on v0.33.1 predate these fixes.

## 2026-12-14: Real-player playtest: issues and fixes (v0.34.0)
**Who:** TongLin (with Claude)
**Did:**
- Playtested v0.33.1 with players and logged three issues (PLAYTEST #4, #5, #10): no sign of where a box goes, the opened tutorial door's ghost, and a blocker in Turnaround. (#6–#9 were art notes, dropped from the list.)
- Fixed #10. Polly raised the tail tip to 3 m from the rack; it locked 2 m above her, and undo couldn't lower it.
**Decided:**
- The tail tip doesn't lock, following v0.32's own rule for parts that are a stepping stone first (the tail column). Locking it only once Polly is on the haunch was the alternative, but it's more code for the same result.
- Autosave every part that has been enabled once, hidden or not, instead of special-casing the tip.
**Problems:** the cause of the undo bug: `Selectable.All` only lists enabled parts, and the tip is switched off when the room autosaves.
- Fixed #5: the opened tutorial door left its ghost. Only things that start hidden show a ghost now; doors that start shown leave nothing when opened.
- Fixed #4 without bringing the guides back: T buys the current room's targets for 0:30 of the deadline.
**Decided (#4):** keep v0.32's hidden targets as the default and make showing them a choice with a cost, so the puzzle stays a puzzle and a stuck pair isn't stuck for good. The cost is time because time is already the game's score (the client rating's "on time" paw). It shows Jerry's own ghosts (they were kept, unseen), so it works for every kind of part, not only boxes.
- Rick's hidden steps in Body (and every platform a switch shows: plank, ledges) were plain clay: `KitSkin` dressed only what was visible and at least 2 × 2 m. They now get the kit's tiles, edges and corners in their own tint (`KitSkin.RevealedTint`, lavender), attached to the platform so they appear with it.
- Fixed #11 (Rigging ▸ Tail): the weight pin was out of leash range from where Rick usually waits. Gave rooms an optional longer leash, 28 m in Tail. Jerry's Tail test placed Polly on the pin directly, so it never met the leash.
- Fixed #12: the timeline's start and end buttons looked identical. They take Animation's own first/last-frame colours, get labels with their frame, and the prompt names the action.
- Fixed #13: the Animation lift, left up at the shelf, was beyond Polly's 3.5 m vertical reach, so a wrong key stranded her. Parts can now have their own vertical reach; the lift's is 6 m. In play that wasn't enough (the floor ends short of the lift, and the timeline buttons took the selection), so the lift now comes keyed low at frame 1, a key players can't replace: "go to start" always brings it down.
- Logged #14 (Relay): paw B's frame-1 key at the far deck is out of reach unless Rick rides it across. Tried pinning it there like the lift, then took that back (paw B starting on the far side was confusing); left open for now. Jerry's Relay test inserts the keys in code, so the hand-keyed route was never played.
- Fixed #15: Relay's decks are 18 m apart, past the 17 m leash, so the room allows 30 m (like Tail in #11).
- Leash audit: walked each room's solution (the hint ladder's last tip) for where each artist has to stand. Six more rooms split them past 17 m: Pounce (whip control vs. the den's pin, ~19.7 m), Three-Point (key rail vs. rim ledge, ~19 m), Golden Hour (sun sent ahead from the start vs. aimed from the terrace, ~18-20 m), Clip Range and Turntable (slider vs. far dial, ~18 m), Frustum (camera operator vs. the stage checkpoint, 18 m and more). Each got a room leash with some margin; `LeashTests` pins the list and checks every other room keeps 17 m.
- Fixed #16: Golden Hour's stage door opened on load (its sensor is out of the sun's range at the start), so the billboard's paw smash played under the department card. Sensors can now wait for their first light; the door stays shut until the sun reaches the terrace. Changes the door's logic before that point: Jerry should know.
- Fixed #17: lamps had no visible beam in the dark Lighting rooms. Added a faint beam cone per lamp in the art layer (range and cone angle from `StageLamp`, so it matches what the game tests). Ruled out brightening the spots, which would undo the rooms' mood. The Tower's partly lit ledges are by design; the beam now shows why.
- Added a debug key, Shift+J: skip to the next room. At first it only moved the artists, so a department skipped into could never publish ("Walk cycle 1/7"); now it finishes the skipped room's parts first.
**Next:** run the test suite in Unity (new tests in `ModelingTests`, `GuideFreeTests`, `RiggingTests` and `AnimationTests`), and check the revealed platforms' tint. The other Animation rooms' hand-keyed routes are untested the same way (Cycle, the review room).

## 2026-12-14: A 3D cursor for the tutorial cube (v0.34.0)
**Who:** TongLin (with Claude)
**Did:**
- Pulled v0.33.1 and played Getting Started in Simplified Chinese. In room 4 there was no sign of where the cube goes: the target isn't drawn since v0.32, and the cat and the far corner the tip names were off screen. Logged as PLAYTEST #3.
- Added `TutorialCursor`: a Blender-style 3D cursor flat on the floor at the cube's target, added at runtime by the art layer.
**Decided:**
- Mark the spot on the floor instead of bringing back the cube's ghost, so the no-guides rule still holds, and only in the tutorial.
- A 3D cursor because the game happens inside Blender. Polly's orange and cream instead of Blender's red, which would read as coral ("you can use this"); the axis-arrow gizmo was ruled out because it looks like the move gizmo.
**Problems:** the kit tiles sit 2 cm above the collider and the halftone print 3 cm, so the cursor's layers sit 7–10 cm up.
**Next:** check it in Unity (room intro, survey with C, undo), and on the showcase playtest whether players find the cube's spot.

## 2026-12-14: Lightweight test builds (v0.33.1)
**Who:** Jerry (with Claude)
**Did:** Built the smallest practical Mac and Windows test builds to send a friend, and attached them to the release.
**Decided:**
- Mono with High stripping, plus a `link.xml` that keeps the game's own code. IL2CPP can't cross-build Windows from a Mac.
- The Mac build stays Universal. An Apple Silicon–only build would save about 30 MB, but wouldn't run on an Intel Mac.
- The builds aren't code-signed (no developer account), so the READ-ME-FIRST explains Open Anyway (macOS) and Run anyway (Windows).
**Problems:** the stripping level set from a script was lost when the build switched platform, until the settings were saved to disk first.
**Next:** a test on a real Windows PC; collect the friend's feedback.

**The session in one place (Dec 13 evening to Dec 14, v0.28 to v0.33.1):**
- v0.28 benchmark review: room intro camera, hints on request, deadline modes, banter, treats, high fives, end card, first macOS build.
- v0.29 producer review: hint ladders, warmer/colder ghosts, pings, client rating, calm set dressing, Blender treat token.
- v0.30 room shapes: a side area in every room, plus the assistant's verbs (snap, fix glitches).
- v0.31 The Tower: Lighting's finale.
- v0.32 no see-through guides: parts lock on arrival.
- v0.33 eight languages with rounded CJK fonts; head key guides in the tutorial only.
- v0.33.1 test builds.

Tests went from 77 to 117.

## 2026-12-14: Eight languages (v0.33.0)
**Who:** Jerry (with Claude)
**Did:** Added a language switch with Simplified and Traditional Chinese, US and UK English, Korean, French, Arabic and Italian.
- Text is translated at the screen (`Loc`), and every IMGUI label goes through it.
- 450 texts per language: room guides, hints, labels, messages, menus, chatter and credits.
- Arabic gets its own shaping and right-to-left layout.
- Settings → Language comes first in both settings menus.
**Decided:**
- Translate on the way to the screen, not in the data. Tests, reports and save data stay English, and composed messages still translate because their templates ({0}, {1}) match the text built from them.
- The catalogue was built from three sources: the scenes' saved strings, the runtime code's literals, and a harvest run. In the harvest run the Editor plays in French and logs every text the tables miss; it found 42.
- Fonts: Jerry saw the UI grow and the type change when switching. OS fallback fonts have line heights of 1.45–2.1 em against the built-in 1.15, and they mixed with Arial on the same line. Now Resource Han Rounded (a rounded face, as Jerry asked for Chinese; Korean too, for one CJK family) and Noto Sans Arabic are bundled. They are subset to the characters used, and their line metrics are set to the built-in font's.
**Problems:** Fonts created from the OS at runtime made every label read "Gizmos" in the Editor on a Chinese system, so that approach was dropped. One-line labels mirrored to the right overlapped the hint badge, so only wrapped paragraphs align right.
Also, at Jerry's request: the key guides over the artists' heads now show in the tutorial only.
**Next:** a native speaker's pass over each language; re-cut the fonts after editing a table.

## 2026-12-14: No see-through guides (v0.32.0)
**Who:** Jerry (with Claude)
**Did:** Jerry asked to remove the transparent guides from all interactive parts. Parts that go to one fixed place should lock there; parts that move repeatedly just lose the guide.
- Slot ghosts, Animation's key-pose ghosts and the onion skins are no longer drawn.
- Locking slots now lock each part the moment it arrives, with no confirm press.
- The tail column, the whip and keyed objects never lock.
- Hints were rewritten to say where things go.
**Decided:**
- Targets had to be findable without a picture. Size, height and angle targets are found by moving until the part clicks into place. Gap fillers belong in the middle of their gap, and the tower crate goes flush against the mezzanine.
- The tutorial cube's spot was arbitrary, so it moved to the far corner by the cat.
- Unlit light-only tiles, see-through barriers and the outlines of hidden steps stay as they are. They show the state of the world, not where to put a part.
**Problems:** Undo skips locked parts, so a bone that locked on arrival after the autosave would have stayed stuck. Undo now lets go of those first. Test helpers no longer press confirm after a part has locked itself.
**Next:** playtest. Without the guides, are the targets still easy to find?

## 2026-12-14: The Tower, Lighting's finale (v0.31.0)
**Who:** Jerry (with Claude)
**Did:** Jerry asked for the "tall shaft" idea from the v0.30 notes, then for it to be a final stage: a round, towering shaft, climbed through every craft, in the Lighting level.
- "The Tower" is Lighting's fifth room, after Golden Hour. It's a round 13 m shaft, open toward the camera, with one floor each for Modeling (crate and hidden step), Rigging (a weighted ramp bone) and Lighting (a spiral of light-only ledges). The publish pad is on the roof.
- On the light spiral each artist lights the other's climb: Polly slides the floor work light under Rick, then Rick turns the hanging pendant round the shaft for Polly.
**Decided:**
- The first version was a square light well inside Lighting, between Three-Point and Golden Hour. Jerry then asked for a round, final, all-crafts tower in the Lighting level, so the well became the tower's top floor, and Golden Hour went back exactly where it was.
- Animation and Rendering floors were left out: Lighting's artists only hold Move and Rotate, and there's no keyframe tool or render camera in this level.
- The order is forced: Rick climbs first. A straight rail at the top can't follow a climber round a curve, but a floor rail can follow Rick, and only someone on the roof can reach the pendant's ring.
- The layout came from simulating the lamps (heights, angles, cones, rail spots) against both artists' jumps before building anything.
**Problems:**
- Several test hops landed on a ledge's very edge, and the artist slid off while waiting. Longer run-ups fixed it.
- The work light's first rail end overlapped the tower wall, so it couldn't move.
- The ramp passed under the gallery's front lip, leaving a 0.4 m step. The gallery moved back to where the ramp tops out.
**Next:** a playtest of the tower with real pairs. Is following the climber with the light fun, or fiddly?

## 2026-12-13: Room shapes and the assistant's verbs (v0.30.0)
**Who:** Jerry (with Claude)
**Did:** Jerry asked for more varied room shapes and for things the artist without tools can do along the way.
- Every department room now has a side area:
  - raised balconies and terraces;
  - sunken bays;
  - L-shaped decks;
  - Rigging's yard with a hole and a strip round it;
  - Lighting's set with a pit.
  They're built with a new `Kit.Wing`, or by splitting a deck into pieces.
- Two assistant verbs: **snap** a partner's almost-matched part home, and **fix the file glitch** in each room (+10 s).
- 8 new tests; 103 in all.

**Decided:**
- **Shapes go on the sides, not across the main path.** Every room's solution, and every test of it, stays as it is, and the shapes still change how each room looks and moves.
- **Each shape keeps clear of any gap or goal ledge it could short-cut.** That means more than Rick's ~5.7 m flat jump and Polly's ~3 m.
- **The operator can't snap their own part.** That's what makes snapping a hand-off and not a shortcut.
- **In Modeling and Rigging, only the artist without tools can fix glitches.** Elsewhere, either can. The verb exists to give the waiting artist a job, so the one holding the tools is told whose job it is.
- **Glitch fixes give time, not paws.** The three-paw rating stays simple; the time helps with "on time".

**Problems:** none so far. The first run of the new tests passed, and the full suite covers the new edges (air walls) and the old shortcuts.

**Next:** playtest. Do assistants go for the glitches by themselves, or only once the banter mentions them?

## 2026-12-13: Producer review: feedback, communication, goals and art (v0.29.0)
**Who:** Jerry (with Claude)
**Did:**
- A second review, from a producer's and lead designer's point of view: [PRODUCER_REVIEW.md](PRODUCER_REVIEW.md). We read every room's tips in order, watched rooms with the decor on and off, and timed the payoff moments.
- Fixed what it found:
  - hint ladders in 7 rooms whose first tip was the answer;
  - ghosts that warm up as a part gets close, plus an "almost!" readout;
  - pings, so the artist without tools can point things out;
  - a client rating of 1–3 paws per delivery, saved and shown on the chapter list and end card;
  - a longer publish hold;
  - calm decor colours;
  - a treat modelled in Blender (`Blender/make_treat.py`);
  - banter that no longer hides behind the centre card.
- 8 new tests (95 in all).

**Decided:**
- **The rating counts only things players control:** delivering, being on time and finding the treats. No points for speed beyond the deadline, so careful pairs aren't punished.
- **The ping marks the thing you face, not a cursor.** There's no free aim on a shared keyboard, and facing is something both players already understand.
- **Decor is calmed by colour, not removed.** It's TongLin's art and it makes the studio cosy. Only the colours that carry meaning were taken away. `KitSkin.CalmDecor = false` brings the old look back.
- **The first room of each department still teaches directly.** Only the later rooms got nudge-first ladders.

**Problems:**
- **A check wrote to the real save.** While checking the publish card in the editor, one check ran under the real save prefix and recorded a Modeling delivery and three treats. They were removed straight away; nothing else was in that save. Rule from now on: editor checks that can publish or collect set `Progress.Prefix` to a scratch value first.
- The first rating row drew its labels straight onto the cream floor, where they couldn't be read, and Polly's publish line was hidden under the card. The row now has its own panel, and banter avoids `Hud.CardRect`.
- With the old 3 s hold, the screen wipe began before the last paw had landed. The hold is now 4.5 s.

**Next:** playtest with 3–5 pairs. Then give the artist without tools a second verb, and vary the room shapes (review, "Still open").

## 2026-12-13: Benchmark review: readability, fairness, story and content (v0.28.0)
**Who:** Jerry (with Claude)
**Did:**
- Reviewed the game against It Takes Two, Split Fiction, Portal 2 co-op, Unravel Two, Pico Park, Biped, We Were Here and Pode, as a player and as a developer: [BENCHMARK_REVIEW.md](BENCHMARK_REVIEW.md). Screenshotted every room from where the artists enter, took overviews of whole rooms, and ran the suite first (77/77).
- Fixed what the review found:
  - a room intro and survey camera;
  - hints on request;
  - deadline modes, with crash recovery as the default;
  - banter between Polly and Rick;
  - 21 treats that also keep the kitten away;
  - high fives;
  - an end card that shows the players' own final frame, their stats and the credits.
- Made the **first player build** (macOS) and added a `-smoke <folder>` launch flag. With it, the build tours every scene, saves screenshots, logs what it finds and any errors, and quits. The smoke run passed: all 7 scenes loaded, every department had its 4 rooms and its treats, there were 0 errors, and the commercial capture and the end card worked.

**Decided:**
- **Studio mode is the default deadline.** Showcase players are strangers, so losing 14 minutes to the clock would end their session. Crunch is still there for anyone who wants it.
- **Treats are gold, not coral.** Coral already means "you can operate this", and the backdrop prints coral fish.
- **Hints wait to be asked for.** The badge says when one is ready, so nobody is stuck without knowing help exists.
- Settings and stats live in a new `Session` class under the same save prefix, so tests never touch a player's choices.

**Problems:**
- The first captured frame was almost black. The film camera sits inside its own body mesh, and the body's inverted-hull ink outline covered the lens. Renderers around the lens and all gizmo lines are now hidden for the shot.
- The room intro first ended while the department's title card was still up, so the first room now holds 2 s longer.
- Banter bubbles landed under the room panel, then over the name tags. They now keep clear of both.
- The banter test passed alone but failed in the full run: its line counter carries over across one play session, so the test now counts from its own start.
- Issue 2 turned out not to happen in real play. The bridge is upright only until Hand-off is solved, so it was only seen when the artists were placed in Publish directly.
- A treat in Rigging's Leg room was placed on the shelf, which belongs to the Tail room. It now sits over the finished leg ramp.
- `PlayerSettings.productName` is still "Out of Frame" from the 2D prototype, so the build's executable is `Out of Frame`. It was left alone because renaming it moves where saved progress is stored. That's Jerry's call.

**Next:** playtest with 3–5 pairs at the showcase (two gamepads), then rewrite the first tips, reshape the corridor rooms, and tone down the decor (see the review's §7).

## 2026-12-08: Fixing the visual-pass issue list (unreleased, commit 94fe5fb)
**Who:** TongLin (with Claude)
**Did:**
- Reproduced Jerry's list first: a sweep with the same placements as `CameraTests`, ray-testing the exact meshes of the new art, found it hiding a player 74 times in Getting Started (all the billboard) and 235 times in Lighting (billboard, platform edges, scratch posts).
- Put the kit, the cat parts and the billboards on the camera's see-through list (`Pipeline.Decor`), so the camera and its tests handle them like Jerry's decor. Same sweep afterwards: 0.
- Removed the tile grout (flush tiles, no per-tile ink), brightened the Lighting rooms without losing the dark mood, and made the title screen fall back to Jerry's screen if its hook breaks.
**Decided:**
- Fix it through Jerry's existing `Decor` list instead of adding a second fade system, so the camera tests cover the art with no test changes.
- The billboard fades as a whole: the camera fades only the shards in the line of sight, which cut a hole in the board.
**Problems:**
- Issue 2 isn't the art: with the kit off (K), Jerry's upright bridge in Publish covers the same third of the view.
- Issue 6 isn't a runtime script: `Kit.Mat` writes `_SrcBlend = SrcAlpha` and Unity 6's URP corrects it to `One` whenever the material loads.
**Next:** Jerry: Publish's camera angle or bridge position (issue 2), and `BlendMode.One` in `Kit.Mat` (issue 6). Both: a playtest with real players (issue 8).

## 2026-12-08: Air walls, and a full test of TongLin's visual pass (v0.27.0)
**Who:** Jerry (with Claude); visual pass by TongLin
**Did:**
- Air walls on every void edge, as a movement guard rather than physical walls (real walls would block the puzzle jumps).
- Pulled TongLin's visual pass (set kit, title island, billboards, interlude), then ran every test and screenshotted every room.
**Problems:**
- The first guard let the capsule's centre past the edge, so its round bottom rolled off. The probe is now thin and stays under the centre.
- Diagonal hops were checked one axis at a time, which blocked Polly's diagonal hop onto the moving stride in Cycle. The real direction is checked first now.
- Found a 1 m hole under Lighting's Exposure doorway that players had only been crossing on momentum.
**Open issues found (not fixed):** see the issue list in the report to Jerry (billboard covering the players in Getting Started, a striped cat tail blocking the view in Getting Started's last room, tile grout lines on every platform, the dark Lighting rooms, camera tests that can't see TongLin's new art, runtime scripts editing material assets).

## 2026-12-01: The kitten (v0.26.0)
**Who:** Jerry (with Claude)
**Did:** Added the kitten as a co-op disruption: it naps on parts (blocking them) and rides on heads (slow, no jumping); either artist shoos it with act, but never off their own head. Built from TongLin's cat model with procedural tail, head and leg motion, a loaf pose when napping and a synthesized meow.
**Decided:**
- It must cost time, never lock a room: it leaves by itself, ignores finished, operated and stood-on parts, has no collider, and is cleared by undo, falls and the deadline. Room 0 of each department is kitten-free so players learn the department's tool first.
- One works, one wrangles: shooing is the partner's job when you're operating or being ridden.
- Visits ramp up through the game; deadlines +45 s each to pay for them.
**Problems:**
- The first screenshots showed a nap off-screen and a kitten too small to read: the camera now keeps the kitten in frame, and its height is fitted on its first visible frame (skinned bounds aren't valid in Awake).
- The scenes kept the old serialized height until rebuilt.
- The shoo prompt stacked with the "move" prompt; act shoos first, so only the shoo prompt shows now.
- The soak test caught a kitten chasing the artists into the next room: it now gives up when they leave its room or get far from its target.
- The Unity MCP server crashed mid-run and was restarted.
- Found, not fixed (TongLin's code): `CatEyes.LateUpdate` in `CatSkin.cs` can run before its `Start` and logs `ArgumentNullException: dest`. This happened before the kitten too.
**Next:** Playtest whether the visit rate feels playful or annoying; tune per department.

## 2026-12-01: Clean platform tops (v0.25.1)
**Who:** Jerry (with Claude)
**Did:** Removed the coral/mint gizmo strips that crossed the top of every movable platform.
**Decided:** The strips read as stray lines in the poster style, and the highlight, prompt and operator tint already tell players a block can move.
**Problems:** None. All 59 tests pass; screenshots checked in Getting Started and Modeling.
**Next:** Structured playtest.

## 2026-12-01: Iteration 4: set dressing (v0.25.0)
**Did:**
- Added a floor print, undersides and themed props in every department.
- Iterated three times on screenshots: the props first sat outside the frame and the floor print didn't tile.

**Problems:** a decorative prop named "Can" broke the Final Frame test, which finds the real can by name. Prefixing dressing fixed it.

**Summary of the four iterations** (scores in `docs/QUALITY.md`): puzzles, sound, meta flow and environment all moved up. The remaining gap to commercial quality needs human playtesting, hand-made art and real audio.

## 2026-12-01: Iteration 3: title, chapters, pause, progress (v0.24.0)
**Did:** built the game around the levels: title screen, chapter select, pause menu, saved progress and settings, fade transitions. Reviewed everything in play screenshots.

**Problems:**
- Unity's test runner appends its own scene to the build list, so "last scene" was wrong under tests. The check now uses scene paths.
- The project enters play mode without a domain reload, so the tests' save prefix would have survived into normal play. All such statics now reset when play starts.
- The title poster was washed out by IMGUI in linear space.
- A screenshot script of mine failed silently on an ambiguous `Object`, which first looked like a missing pause menu.

## 2026-12-01: Iteration 2: sound and feedback (v0.23.0)
**Did:**
- Synthesised all sound effects and music in code, so the public repo has no licensing questions.
- Hooked a sound to every gameplay event and added particle bursts.
- Self-tested by measurement: levels, clipping and DC offset. I also exported WAVs and checked spectrograms for structure and noise.

**Limits:** I can't listen. Whether it actually sounds good needs a person; the volume keys and M make it easy to judge and adjust.

## 2026-12-01: Iteration 1: a review room per department (v0.22.0)
**Asked:** raise puzzle difficulty, self-test thoroughly, and iterate everything (visuals, UI, levels) towards commercial co-op puzzle quality.

**Did:**
- Wrote a benchmark checklist (`docs/QUALITY.md`) and scored the game honestly; audio and meta flow are the weakest.
- Iteration 1 targeted puzzle difficulty: one review room per department, each designed on paper first, then measured (numerical sweeps of lamps and cameras), then built and tested.

**Problems found by self-testing (all fixed before release):**
- **Golden Hour:**
  - The sun became unreachable after the second half was lit, so the rail now reaches the terrace.
  - The longer rail let one setting light the whole bridge, so the sun's range dropped to 12 m.
- **Cycle:** the perch always targeted the stride, so the perch now sits beside the hoist.
- **Turntable:**
  - Panning from the far end couldn't frame the first tiles, so the camera is remote.
  - The clip window could cover three tiles, so it's 3.5 m.

**Next:** audio, then title screen, pause and chapter select, then game feel, then environment.

## 2026-12-01: Reach to the surface, and who's driving (v0.21.0)
**Asked:**
- Rick couldn't control the platform in the first level ("not close enough" while standing right next to it).
- Make a platform orange while Polly controls it and blue while Rick does.

**Did:**
- Probed Rick's spots around the tutorial platforms. "Get closer" came from reach being measured to the object's pivot, which for the bridge is its hinge at one end.
- Switched every reach check to the object's nearest surface and made the feedback say why.
- Added operator colours.

**Decided:**
- Keep the reach numbers and only change what they're measured to. Standing next to something now means next to any part of it.
- Tint only controlled (modal) objects. Buttons manage their own colours.

## 2026-11-30: One illustration: set, props and UI in the poster's style (v0.20.0)
**Asked:** make every component match the background's visual style.

**Did:**
- Screenshotted every room of every department before changing anything.
- Re-themed `Palette` from the poster and rebuilt the scenes in it.
- Added ink outlines to the set and restyled the whole interface.
- Iterated on screenshots until it read as one picture.

**Decided:**
- Change colours at the source (Palette and Kit) instead of patching at runtime, so built scenes and the editor match. TongLin's runtime dressing still layers on top without conflict.
- Keep Blender's layout (tabs, status bar) for the story, but drop its greys.

**Problems:**
- The UI came out washed out because IMGUI gamma-encodes colours in a linear project. The colours are now converted first.
- Lavender ambient light turned the cream tops mauve, so the fill is now warm-neutral.
- Name tags covered the title card, so the HUD now draws on top.

## 2026-11-30: Never stranded behind a finished part (v0.19.0)
**Asked:** fix TongLin's PLAYTEST #2 (Rigging ▸ Tail locked after it's done, stranding Polly).

**Did:**
- Falls now return the artist to their last safe footing instead of the room start.
- Undo reopens deliverables finished since the autosave.

**Decided:**
- Undo, not "unlock when someone is stranded": undo is what the design already promises ("a room can never soft-lock").
- Safe footing deals with the common case without the player losing any work.

**Problems:** the first version kept a stale safe spot across teleports, which the stricter test caught. Now any teleport forgets it.

## 2026-11-30: Spine shortcut closed, camera sweep (v0.18.0)
**Asked:** block the shortcut, and test every camera so the player can always see Polly and Rick at the same time.

**Did:**
- Added a see-through barrier at the far edge of Rigging ▸ Spine that clears when the spine is posed.
- Added a camera sweep for all 6 departments: about 18,400 placements of the two artists up to the leash apart, in every room and across room borders. Every placement shows both artists, fully on screen and unhidden.

**Decided:** to gate the room on the deliverable instead of tweaking jump physics. Any part-pose of the spine makes a ramp, so no slope limit could close the route on its own.

**Checked:** with a mutant camera (zoom-to-fit disabled), the sweep fails 1,645 placements, so it really catches framing bugs.

## 2026-11-30: TongLin's characters and the camera fix (v0.17.0)
**Who:** TongLin (models, animation, playtest), Jerry with Claude (fix).

**Did:**
- Pulled TongLin's Polly and Rick models, animators and the new playtest log.
- Reproduced PLAYTEST #1 with a test: Polly can run up a half-posed spine and jump into the next room, and then both artists were off-screen.
- Found the cause and fixed it: the camera had been orthographic all along (the 2D template default), so zoom-to-fit never worked.
- Made the camera perspective, with a frustum-correct fit and framing across rooms, and made occluders draw shadows-only.

**Problems:**
- Unity re-serializes some of TongLin's FX materials on import (a URP material upgrade). These changes were left out of this commit.

**Next:** playtest again with the new camera; tune room distances now that zoom really works.

## 2026-11-29: Tutorial and guidance (v0.16.0)
**Asked:** add introductory levels and dynamic or text guidance inside the main levels, because the controls were hard to grasp.

**Did:**
- Added Getting Started, a practice department with no deadline (4 rooms).
- Added the guidance layer: room panels with escalating hints, floating key prompts, name tags, "why it didn't work" bubbles and a controls card.
- Wrote guide text for all 15 department rooms.

**Problems:**
- The tutorial's landing floor briefly filled the practice gap.
- The warm-up checkpoint needed both artists inside at once, which is now fixed: each artist only has to reach it once.
- Unity was left in play mode and refused a build, so the build script now has to leave play mode first.

**Next:** hand-playtest with new players and tune hint timings and text.

## 2026-11-29: Docs for the rebuild (v0.15.0)
**Did:** rewrote the game design and level design to match the rebuilt game (nothing from the old approach is described as current any more), refreshed both READMEs and the character abilities, and created GitHub Releases for v0.10.0 to v0.15.0.

**Next:** hand-playtest all five departments, pick the character look, then model Polly, Rick, the cat, the bowl and the can.

## 2026-11-29: Rebuild step 5: Rendering (v0.14.0)
**Did:**
- Built Rendering around Blender camera concepts: the clip range, the camera frame, and the final F12 render.
- The characters' render traits decide the finale: Polly has to leave the shot she composed, while invisible Rick presses Render.
- All five departments are now playable in order.

**Problems:** the first frustum layout could be framed entirely from one setup. I narrowed the lens, spread the diagonal, and added a test that checks both "never all at once" and "every neighbouring pair is frameable".

**Next:** rewrite the design docs and READMEs for the new logic; publish releases.

## 2026-11-29: Rebuild step 4: Lighting (v0.13.0)
**Did:** built Lighting around "only what's lit is real" plus the characters' render traits. Polly (a mesh) casts a shadow, which is the only thing that can open the exposure door but can also spoil the cat's key light. Rick (an armature) never shadows anything.

**Problems:**
- Tiles must ignore the artists; otherwise Polly, standing on a lit tile, would erase her own floor.
- The nearest bridge tile sat 0.4° outside the cone, so the cone is now 34°. I added a test that the bridge can't be lit from the wrong rail spot.
- Every lamp was mounted above Polly's head, so her shadow never mattered for the cat. The key lamp now sits on a low rail.

**Next:** department 5, Rendering.

## 2026-11-29: Rebuild step 3: Animation (v0.12.0)
**Did:** built Animation around a real keyframe workflow: pose (Polly), key (Rick), change frame, play. Only playback can carry the operator, so the department's deliverable is literally what moves the team forward.

**Problems:**
- The lift was embedded in the floor slab, so the grab's collision check blocked it; the floor now stops short of the lift.
- The relay hand-off had no time window, because ping-pong reversed instantly at frame 48. Added a 1-second hold at each end, the same as held keys.

**Next:** department 4, Lighting.

## 2026-11-29: Rebuild step 2: Rigging (v0.11.0)
**Did:** built Rigging around posing. The bones are the paths: a spine bridge, a leg ramp, and a tail that swings Polly across via a rig control. Polly's weight frees the shin and shows Rick's islands.

**Problems:**
- A control could drive its bone before the bone had captured its rest pose, which produced an invalid quaternion. Fixed by initializing the rest pose on first use.
- `GameObject.Find("Spine")` found Rick's own spine mesh, so the bones were renamed.
- The separation limit pushed Polly sideways off the ramp when the test left Rick far behind. It's working as designed, so the test now keeps Rick near.

**Next:** department 3, Animation.

## 2026-11-29: Rebuild from scratch, step 1: core + Modeling (v0.10.0)
**Who:** Jerry (direction), Claude Code (code)

**Asked:** recreate the levels strictly as the five pipeline stages, each a separate step; better camera and puzzle/completion logic; harder. Then: reuse nothing and drop the *Pode*-derived approach.

**Did:**
- Deleted the old game code and the old 2D prototype from `main` (both kept in v0.9.0).
- Wrote a new core: `Avatar`, `ToolBelt` with modal tools (`Grabbable`, `Scalable`, `Extrudable`, `Rotatable`), `Motion` (riding moving and scaling objects), `Slot` deliverables, `Stage` (deadline, autosave, undo, publish), `ShotCamera`, a Blender-style `Hud`, and a new level `Factory`.
- Built department 1 (Modeling) with 6 passing tests.

**Decided:**
- The department's owner holds the tools, and the other artist traverses the scene.
- Operating freezes the operator, and you can't operate what you stand on, which forces the hand-off.
- Deadline failure restarts the department.

**Problems:** test leaps needed timing fixes, and the tail column's reach was 0.1 m too short from the exit edge, so it's now 5 m.

**Next:** department 2, Rigging.

## 2026-11-29: Final level design (v0.9.0)
**Who:** Jerry (direction), Claude Code (design)

**Did:** stopped changing the demo, which is frozen at v0.8.0 with 12/12 tests passing. Wrote the full level design for the official version (`docs/LEVEL_DESIGN.md`): prologue, 5 levels × 4 rooms, epilogue, and a style concept for each level.

**Decided:**
- **Rule:** every interaction is a real Blender operation of that pipeline stage, and every solved room visibly finishes part of the commercial.
- **Room pattern:** intro → interdependence → twist (node layer) → deadline run.
- **Art direction:** from grey viewport to full colour; the music adds one instrument per level.
- **Recommended Dec 15 scope:** Tier A, meaning the prologue, all of Level 1 and the Level 5 finale.

**Next:**
- Jerry picks the character look (A, B or C) and names the cat.
- Then build Tier A. Assets (characters, the cat, the MEOW-MUNCH can) can be modeled in Blender/Maya once the look is chosen.

## 2026-11-29: Characters finalised, MEOW-MUNCH, versioning (v0.7.0, v0.8.0)
**Who:** Jerry (direction), Claude Code (docs, art, code)

**Did:**
- Fixed the character definitions:
  - Polly is a female modeler, in Blender orange `#E87D0D`.
  - Rick is a male rigger and animator, in Blender blue `#265787`.
- Wrote three look options for Polly and Rick, with a silhouette concept sheet (`docs/CHARACTERS.md`).
- Designed the **MEOW-MUNCH** wordmark: round strokes, a paw-print O and a toe-bean hyphen.
- Defined the cat as a small dark grey cat with yellow-amber eyes, in the spirit of the cat from *Flow*.
- Collected freely licensed reference images (dark and grey cats, the Blender UI, the node editor) with credits.
- Repository housekeeping:
  - Deleted the feature branch, so `main` is now the only branch.
  - Gave every past milestone a version tag (`v0.1.0` to `v0.6.0`) and a GitHub Release.
  - Added `CHANGELOG.md`, `NOTICE.md` and this log.
- **v0.8.0:** re-skinned the playable demo with the new characters and Blender palette (details in the CHANGELOG).

**Decided:**
- **No *Flow* stills in the repo,** because it's public and the film is copyrighted. We link to it instead, and our cat is our own model.
- **Blender colours yes, Blender logo no.** The colours are fine as homage, but the logo is a trademark.
- **Recommended look option: B, "Mentor and Rookie".** Big, heavy Polly next to small, light Rick matches the mechanics and reads clearly from the high camera. Waiting on Jerry's pick.

**Problems:**
- One promising reference photo showed a real cat food brand's cans, so we dropped it.
- An unescaped `&` broke the concept-sheet SVG; we fixed it by writing "and".

**Next:** Jerry picks look A, B or C, and we name the cat. Then rebuild Level 1 as Modeling and Level 2 as Rigging (design doc, section 7).

## 2026-11-29: Pipeline story, design v1 and v2 (v0.5.0, v0.6.0)
**Did:**
- v1: added the backstory. Two animators are pulled into their 3D software, and each pipeline stage (Modeling, Rigging, Animation, Lighting, Rendering) becomes a level. Mesh + rig co-op.
- v2: set the story in **Blender** with Blender-style UI, made the film a **cat food commercial** starring a cat, and replaced any villain with the **deadline**, shown through a purge wall in "deadline runs". Puzzle rooms stay untimed.
- Fast-forwarded `main` to the work branch; the old `main` was tagged first.

**Decided:** being caught by the deadline reverts you to the room's autosave, never to game over. The pressure stays in the story without punishing thinking.

## 2026-11-28: Three directions in one night (v0.2.0 → v0.4.0)
**Did:**
- Snapshotted the original 2D "Out of Frame" prototype (v0.2.0).
- Built a *Biped*-style 5-level 3D greybox (v0.3.0). The plank balance never fully worked, and the demo was superseded.
- Pivoted to a *Pode* / *River Tails*-style 3-level demo (v0.4.0): Stone (heavy, sinks, pushes, raises pillars) and Sprout (high jump, fears water, grows vines). 12 play-mode tests, all passing.

**Problems and lessons:**
- Unity play mode freezes when the editor isn't focused, so tests set `Application.runInBackground = true`.
- Injected keyboard events don't reach the game, so `PlayerController` has scripted-input hooks for tests.
- The camera leash used to zero the player's velocity, which threw players off moving platforms. It now limits only steering.

**Decided:** before every change of direction, tag and push the current state so we can always go back.

## 2026-11-23 → 11-28: Proposal and setup (v0.1.0)
**Did:**
- Wrote the project proposal (EN + zh).
- Pinned Unity 6.3 LTS `6000.3.29f1` for both machines (Jerry on macOS, TongLin on Windows).
- Created the empty URP project.
