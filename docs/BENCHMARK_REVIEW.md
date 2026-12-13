# Benchmark review (v0.28.0)

**English** | [中文](BENCHMARK_REVIEW.zh-CN.md)

This review was written on 2026-12-13, two days before the class showcase. It compares the game at v0.27.0 (plus TongLin's visual-pass fixes) with commercially successful two-player co-op puzzle-adventure games, from two angles: an experienced player's and a game developer's. Each finding is either fixed in v0.28.0 or, if it needs people or more time, listed as open with a recommendation.

Commercial games are used here as a **quality bar only**. None of their mechanics, levels, characters or art are copied.

## 1. How this was evaluated
- **Played in the editor:** every room of all six departments, from where the artists walk in (24 screenshots), plus an overview of every room in three departments.
- **Read the code:** the core systems (`Stage`, `ShotCamera`, `Guide`, `ToolBelt`, `Kitten`, `RenderShot`) and both art layers.
- **Ran the full test suite** before changing anything: 77/77 passed.
- **Compared with the benchmark games below:** public design interviews and reviews, plus the games themselves.

## 2. The benchmark games and what they do well

| Game | Why it's a benchmark | What we take from it |
|---|---|---|
| ***It Takes Two*** (Hazelight, 2021) and ***Split Fiction*** (2025) | Built for co-op from the start. Each player has a different role in every level, and the mechanics keep changing. | Hazelight's designers describe three kinds of co-op moments: parallel, alternating and simultaneous. Pacing between them is the hard part. The two leads talk all the time, so the story happens *between* the puzzles. 25 optional minigames are hidden in the levels. |
| ***Portal 2*** co-op (Valve, 2011) | The reference for co-op puzzle rooms. | A co-op puzzle that one player can solve alone doesn't count. Rooms are readable from the entrance. Players get a ping tool and gestures, including the famous high five. Playtests showed that players often miss the cue they need, so cues get made more visible. |
| ***Unravel Two*** (Coldwood, 2018) | A warm, two-character puzzle-platformer. | Shared mechanics with very little complexity. Checkpoints are close together. Story is told through vignettes. 20 optional challenge levels. |
| ***Pico Park*** (Tecoppy) | A minimal co-op puzzle game. | Simple controls: every player's movement affects the group, so play becomes a constant conversation. Playful contact between players, such as standing on each other. |
| ***Biped*** (NExT Studios, 2020) | Physical two-player co-op. | Coordination is both social and hand-eye. Coins to collect along the way. Fixed, readable views. |
| ***We Were Here*** series | Asymmetric communication puzzles. | Each player knows only half of the puzzle, so they have to talk. |
| ***Pode*** (Henchman & Goon, 2018) | Calm diorama co-op. | One readable shot per room. It teaches with no text at all. |

What they share, and what this review scores against:
1. **The goal is readable before you start.** You can see what the room wants.
2. **The game teaches by doing, not by reading.** Help exists, but you ask for it.
3. **Failure is cheap.** You restart close to where you failed.
4. **The two characters carry a story and a relationship.**
5. **There's a reason to explore and replay:** collectibles, secrets, optional challenges.
6. **The players can express themselves to each other:** emotes, high fives, play that isn't a puzzle.
7. **There's a payoff:** a finale, an ending and credits.
8. **It runs as a finished build** and holds up in front of strangers.

## 3. Strengths (keep these)
- **The core idea is original and strong.** "Department hand-off" means each department gives the tools to one artist. "You can't operate what you stand on" forces real interdependence, which meets Portal 2's test that a co-op puzzle mustn't be soloable. Every room is tested both ways: the intended solution works, and the known shortcuts don't.
- **The traits fit the story.** Polly is a mesh: heavy, casts a shadow, shows up in renders. Rick is an armature: light, casts no shadow, never renders. These turn into Lighting and Rendering puzzles that couldn't exist anywhere else.
- **Robustness is better than most student games.** Undo can never soft-lock a room, falls return you to safe ground, the camera is swept across about 18,000 placements, and air walls stop accidental falls. There were 77 tests before this review.
- **The game around the levels is complete:** title screen, chapters, pause menu, saved progress, settings, transitions, and TongLin's interlude and art pass.

## 4. Findings: an experienced player's view

| # | Finding | Benchmark | Severity | v0.28.0 |
|---|---|---|---|---|
| P1 | **You can't see the goal when you walk into a room.** The camera frames only the two artists, at a minimum of 11 m. In most rooms the ghost, gap or exit is off-screen at the start: Head, Spine, Two Keys, Key Light and Clip Range all open on an empty deck. | Portal 2 rooms are readable from the door; Pode and Biped use whole-room shots. | High | **Fixed:** each room opens with an **establishing shot** that widens to take in its goals for 3.2 s (5.2 s in a department's first room, under the title card). **Hold C (pad Y)** to survey the whole room at any time. |
| P2 | **The text gives the solution away.** Hints 2 and 3 appear by themselves after 40 s and 80 s, so a pair that is thinking gets the answer anyway. | Help in commercial puzzle games is opt-in; the level teaches. | High | **Fixed:** hints are now **on request**. A pulsing "hint ready · H" badge appears, and H (pad LB) reveals the next hint. Settings can switch back to automatic. *Still open:* the first tip in several rooms still names the steps (see §7). |
| P3 | **Missing the deadline throws away up to 14 minutes of shared work.** Crunch-style restarts are rare in the genre and are the most likely thing to put off first-time players at the showcase. | Close checkpoints (It Takes Two, Unravel Two). | High | **Fixed:** a **Deadline** setting with three modes. **Studio** (the default) "crashes" Blender, recovers the autosave and gives +2:00. **Relaxed** has no limit. **Crunch** keeps the original restart. |
| P4 | **Polly and Rick never speak.** The story is told only by the clock, the title cards and the hint text, and the mentor/rookie relationship in the character notes never appears on screen. | It Takes Two and Split Fiction tell their story through constant dialogue between the leads. | Medium | **Fixed:** **banter**. Speech bubbles appear when a department opens, when each room is solved, when the kitten first appears, when time runs low, after a fall, on a high five and on publishing. Over the night the two go from "senior and rookie" to partners. It can be turned off in Settings. |
| P5 | **There's nothing to find.** There are no secrets and no reason to replay a department. | It Takes Two's 25 minigames, Biped's collectible coins, Unravel Two's challenge levels. | Medium | **Fixed:** **21 MEOW-MUNCH treats**, one in every room plus one in practice. They sit off the main path: over voids, at the top of Rick-only jumps, on a half-posed spine, over light-only tiles. They're saved, counted on the HUD, the chapter list and the end card, and **tie into the kitten**: a found treat sends a visiting kitten off to eat it and delays the next visit by 35 s. |
| P6 | **There's no way for the players to just be a team.** | Portal 2's gestures and high five, Pico Park's playful contact. | Low | **Fixed:** **high five**. Stand side by side and both press act: a hop, a sparkle and a clap, counted on the end card. Pressing act alone next to your partner invites one. |
| P7 | **There's no payoff.** After the final render the game cuts back to the title, and the commercial the players made is never shown. | Every benchmark ends with a finale and credits. | Medium | **Fixed:** an **end card**. It shows *your commercial* (the final frame exactly as the players composed it, captured by the film camera when the render finishes, without Rick, who never renders), the night in numbers (delivery times, treats, shoos, high fives, falls, undos) and credits. |
| P8 | **The kitten only costs time.** The only counterplay is shooing it. | | Low | **Improved** through P5: treats buy peace from the kitten. |
| P9 | **The decor competes with what you can operate.** Paw rugs, scratching posts, floating props and colourful cat beds fill the start decks, while coral is supposed to mean "you can use this". | Pode and Biped keep the interactive parts the most saturated things on screen. | Low | Open: an art decision for TongLin (see §7). |
| P10 | **The rooms are corridors.** Every room is start deck → gap → exit, and the large start decks have nothing to do on them. | Benchmark rooms are more three-dimensional, with puzzles around you. | Low | Open: level work after the showcase (see §7). |

## 5. Findings: a game developer's view

| # | Finding | Severity | v0.28.0 |
|---|---|---|---|
| D1 | **No player build has ever been made.** The showcase will run the game, so it has to be tested outside the editor: Resources, shaders that are only found at runtime, input and resolution. | High | **Done:** a macOS build (`Builds/`, git-ignored), launched and smoke-tested. See the DEVLOG. |
| D2 | **Open issue 6:** `Kit.Mat` wrote `_SrcBlend = SrcAlpha`, and URP 17 rewrote it to `One` every time the material loaded, so `Ghost.mat` showed a diff on every machine. | Low | **Fixed:** `Kit.Mat` writes `BlendMode.One`. |
| D3 | **Open issue 2:** the Publish room's bridge covers the view. | Low | **Checked, and not a bug in real play.** The bridge stands upright only until Rick poses it flat in Hand-off, which is required before anyone reaches Publish. It only stands upright in sweeps and screenshots that place the artists in Publish directly. Checked with a screenshot of the posed bridge. |
| D4 | **The art layer reaches into private code.** `LevelTitle` calls `TitleScreen`'s private `_menu`, `Start` and `Update` through reflection. It falls back safely, but any rename breaks the new title silently. | Low | Open: give `TitleScreen` a small public API (see §7). |
| D5 | **A known console exception:** `CatEyes.LateUpdate` in TongLin's `CatSkin.cs` can run before `Start`. | Low | Open: it's TongLin's file and harmless spam, so it's left for them. |
| D6 | **The full suite takes about 11.5 minutes,** mostly the camera and air-wall sweeps. That's too slow to run after every small change. | Low | Open: suggest a quick smoke subset for iteration. |
| D7 | **Two players share one keyboard.** Rick's keys (arrows, Right Shift, Enter) are cramped, and cheap laptop keyboards can drop simultaneous presses (ghosting). | Medium | Recommendation: **use two gamepads at the showcase.** Everything works on a pad, and the controls card now lists the new keys. |
| D8 | **Accessibility:** there's no text-size option or key rebinding. Orange and blue is a colour-blind-safe pair. | Low | Open. |

## 6. What v0.28.0 changed

| Area | Change | Files |
|---|---|---|
| Readability | Room establishing shot (3.2 s, once per room); hold C / pad Y to survey the room | `Core/ShotCamera.cs` |
| Teaching | Hints on request (H / pad LB), "hint ready" badge, setting | `Core/Guide.cs`, `Core/RoomGuide.cs` |
| Fairness | Deadline modes: studio (crash recovery, +2:00), relaxed, crunch; a "Crash recovered" card | `Core/Stage.cs`, `Core/Hud.cs`, `Core/Session.cs` |
| Story | Banter between Polly and Rick in every department | `Core/Banter.cs` |
| Content | 21 treats (one per room), saved, counted, and they delay the kitten | `Core/Treat.cs`, `Core/Kitten.cs` |
| Co-op expression | High five | `Tools/ToolBelt.cs` |
| Payoff | Final frame captured, end card with stats and credits | `Rendering/RenderCam.cs`, `Rendering/RenderShot.cs`, `Core/EndCard.cs`, `Core/TitleScreen.cs` |
| Settings | Deadline, hints, chatter | `Core/PauseMenu.cs` (shared with the title) |
| Fixes | Issue 6 (blend mode); issue 2 checked | `Editor/Kit.cs` |
| Tests | `DepthTests`: 10 new tests (87 in total, all passing) | `Tests/DepthTests.cs` |

## 7. Still open (needs people or time)
1. **Playtest with 3–5 pairs at the showcase** (use `docs/PLAYTEST.md`). Watch where they stop, whether they find the survey key, how many treats they find, and whether they choose to ask for hints.
2. **Rewrite the first tips** so they name the goal, not the steps (for example "Rick can't cross 6 m. Can something fill the gap?"), and let the room's layout teach the rest.
3. **Room shape:** add one vertical or side space per room so rooms stop reading as corridors. Shrink the empty start decks.
4. **Art hierarchy (TongLin):** keep operable parts the most saturated things on screen, and tone down the decor on the start decks.
5. **A public API for the title screen** (`TitleScreen.Menu`, `TitleScreen.Tick()`), so `LevelTitle` doesn't need reflection.
6. **Accessibility:** text size and key rebinding.
7. **Real audio and hand-made art**, as noted in `QUALITY.md`.

## Sources
- Hazelight on designing for co-op: [Unreal Engine interview](https://www.unrealengine.com/developer-interviews/it-takes-two-lovingly-marries-story-and-gameplay-together), [Game Informer feature](https://gameinformer.com/feature/2021/02/12/splitting-up-together), [AV Club interview with Josef Fares](https://www.avclub.com/josef-fares-it-takes-two-interview)
- Portal 2 co-op: [PC Gamer interview with Valve](https://www.pcgamer.com/interview-valve-on-their-insane-portal-2-ideas), [Game Informer: making a test chamber](https://gameinformer.com/b/features/archive/2010/03/17/thinking-with-portals-making-a-test-chamber.aspx), [GameSpot hands-on](https://www.gamespot.com/articles/portal-2-co-op-hands-on/1100-6286739/)
- Unravel Two: [EA director interview](https://www.ea.com/en-us/news/unravel-two-director-interview-co-op), [CGMagazine review](https://www.cgmagonline.com/review/unravel-two-ps4-review/)
- Pico Park and Biped: [Nodal](https://nodal.gg/game/pico-park-1509960), [CBR: puzzle games to play with a partner](https://www.cbr.com/best-puzzle-games-to-play-with-a-partner/)
- We Were Here Too: [PC Gamer](https://www.pcgamer.com/au/two-players-co-operate-to-solve-linked-escape-rooms-in-we-were-here-too)
