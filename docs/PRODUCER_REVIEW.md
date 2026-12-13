# Producer review (v0.29)

[中文](PRODUCER_REVIEW.zh-CN.md) · Previous pass: [BENCHMARK_REVIEW.md](BENCHMARK_REVIEW.md)

The second review pass, done after v0.28. This time the game was looked at the way a producer and lead designer would look at a vertical slice before a showcase. The questions: what does a pair of strangers feel, minute by minute? Where does the game waste their time or attention? What would make them want to play again?

## How it was reviewed

- **Read every room's guidance** as a player would see it: goal, then tip 1, 2 and 3 in order. The question for each room was how much the tips give away, and how early.
- **Watched each room with the decor on and off** (K toggles it) to separate signal from noise.
- **Timed the moments that matter.** How long does each player hold the controller with nothing to do? How long does the payoff stay on screen? How do you learn that you were close?
- **Checked every v0.28 system** (treats, banter, intro camera, end card) for how they combine with what was already there, not just whether they work.

## Scorecard (own estimate, 1–5)

| Area | v0.28 | v0.29 | Why it moved |
|---|---|---|---|
| Core idea / hook | 4.5 | 4.5 | Already strong: a Blender pipeline as level design. |
| Puzzle design | 3.5 | 3.5 | Rooms unchanged; see open items. |
| Guidance and onboarding | 3.5 | 4 | The hints now go from a nudge to the solution, instead of giving it away first. |
| Moment-to-moment feedback | 3 | 4 | Ghosts warm up as a part gets close and say "almost!". |
| Co-op communication | 3 | 4 | Pings: the partner without tools can point things out. |
| Replay and goals | 2.5 | 3.5 | The client rates each delivery 1–3 paws. |
| Visual readability | 3.5 | 4 | Decor no longer uses the gameplay colours; the treat has a shape all its own. |
| Payoff moments | 3.5 | 4 | The publish card holds long enough to read, and shows the rating. |

## Findings

Severity: **High** means a pair of strangers will feel it in the first session. **Medium** means it costs depth or polish. **Low** means it's a nice-to-have.

### Game design and mechanics

**PR1. The first tip gave the solution away (High, fixed).**
In 7 of the later rooms, the first tip that appears on entering was the full step-by-step answer. Examples:
- Modeling's Tail and Turnaround.
- Rigging's Leg and Tail.
- Animation's Relay.
- Lighting's Three-Point.
- Rendering's Final Frame.

The benchmark games treat the "aha" as the reward. Portal 2 gives no hints at all, and It Takes Two only shows which button to press. Handing over the answer before the players have looked at the room removes the reason the room exists.

*Fix:* each of those rooms now uses a real ladder:
1. A nudge: what matters, what each artist can and can't do.
2. The key insight: what to do first, or the trick.
3. The full solution.

Tips 2 and 3 still arrive at 40 s and 80 s, and since v0.28 only when someone asks (H). The first room of each department still teaches its tool directly. A test checks that no first tip gives more steps than the last.

**PR2. Getting parts into ghosts was guesswork (High, fixed).**
To match a ghost you drive a part to within 0.3 m (or 0.3 of scale, or a few degrees). The only feedback came at the end: confirm, and it snaps in or doesn't. Players overshoot, back off and try again. That loop is busywork, not puzzling.

*Fix:* while a part is being operated, its ghost warms from cream to mint as the part gets closer. Within 2.5× the tolerance it pulses, and the HUD adds **"almost!"** to the operator's readout. Players learn the tolerance by feel.

**PR3. The partner without tools had nothing to say (High, partly fixed).**
Each department gives one artist every tool. In the first rooms the other artist mostly waits, rides along or stands on things. That's fine in a pair of friends sitting side by side who talk. At a showcase, with strangers or players who don't share a language, the waiting artist has no way to help.

*Fix:* **pings**. Polly presses Q, Rick / or Right Ctrl, or RB on a gamepad. The ping marks what you face: a part ("Rick: move this"), a button, the publish pad or a treat. If you face nothing, it marks the floor ahead. A diamond in your colour bobs over the spot for 4 s, and its tag sits on the screen edge when the spot is off screen. The waiting artist becomes the spotter.

*Structural fix (v0.30):* the artist without tools is now the **assistant**, with two verbs of their own. They snap the partner's almost-matched parts home, and they fix the file glitch in each room. Every room also got a side area for them to explore. See GAME_DESIGN §8d.

**PR4. There was no goal beyond finishing (Medium, fixed).**
The best clock was saved and v0.28 added treats, but nothing tied them into a goal. Pico Park and Biped keep players going with simple, visible marks of mastery.

*Fix:* the **client's rating**, 1–3 paws for each delivery:
- One paw for delivering.
- One for delivering on time: no crash recovery, or in relaxed mode, within the deadline.
- One for finding every treat in the department.

The best rating is kept. It's shown on the publish card (the paws pop in one by one, each with its reason), in the chapter list ("rating 2/3") and on the end card, which also totals all five departments ("12/15 paws").

**PR5. The payoff was over before you could read it (Medium, fixed).**
The game moved on to the next department 3 s after publishing. Once the rating was added, the screen wipe started before the third paw had settled. The hold is now 4.5 s.

**PR6. The tutorial described a rule that no longer exists (Medium, fixed).**
The practice file's last tip still said the department restarts at the deadline, which hasn't been the default since v0.28. It now explains crash recovery, points to the setting, and mentions the treats.

### Art and readability

**PR7. Decor used the colours that carry meaning (High, fixed).**
The set dressing (paw rugs, toy mice, fish toys, scratch posts, cushions) used the kit's full palette:
- **Blue** rugs and mice look like Rick's blue "operating" tint.
- **Coral** fish look like the "you can use this" colour.

In a puzzle game, colour is information. Decor that borrows it makes players walk up to rugs.

*Fix:* decor now has one calm department tone, between the set's wall and floor colours, and keeps its ink outline. It still reads as a cosy studio, and only gameplay uses the signal colours. A test checks that decor stays well below the saturation of the operating colours.

**PR8. The treat needed a shape of its own (Medium, fixed).**
The v0.28 treat was a fish made from primitives, and the set dressing already scatters fish toys. It's now a real asset made in Blender (`Blender/make_treat.py`, run headless): a golden coin stamped with the MEOW-MUNCH paw on both faces. It has two material slots (gold and paw, set in the game) and the same ink hull as the rest of the set. No other prop is round and gold, so it reads as "collect me" from the high camera.

**PR9. Speech bubbles were hidden behind the centre cards (Low, fixed).**
The banter line that plays on publishing appeared under the Published card. Bubbles now keep clear of the centre card and the rating, as they already did for the room panel.

### Production

**PR10. Visual checks wrote to the player's real save (process, fixed in practice).**
While checking the publish card in the editor, one check ran under the real save prefix and recorded a Modeling delivery and three treats. They were removed straight away; the real save held no other progress. From now on, any check that can publish or collect sets `Progress.Prefix` to a scratch value first (as tests and `-smoke` already do). This is noted in the DEVLOG so the next person doesn't repeat it.

## Change list

| # | Change | Where |
|---|---|---|
| PR1 | Hint ladders rewritten in 7 rooms; the tutorial's deadline line corrected | `Editor/Factory.cs` (scenes rebuilt) |
| PR2 | Ghosts warm up as a part gets close; "almost!" readout | `World/Slot.cs`, `Core/Hud.cs` |
| PR3 | Pings (Q, / or Right Ctrl, RB) | `Core/Ping.cs` (new), `Core/Stage.cs`, controls card |
| PR4 | Client rating, 1–3 paws, saved; on the publish card, chapter list and end card | `Core/Progress.cs`, `Core/Stage.cs`, `Core/Hud.cs`, `Core/TitleScreen.cs`, `Core/EndCard.cs` |
| PR5 | Hold after publishing: 3 s → 4.5 s | `Core/Stage.cs` |
| PR7 | Calm decor tone (`KitSkin.CalmDecor`) | `Art/Levels/Scripts/KitSkin.cs` |
| PR8 | Blender treat token | `Blender/make_treat.py`, `Art/Props/Treat/Resources/TreatToken.fbx`, `Core/Treat.cs` |
| PR9 | Banter keeps clear of the centre card | `Core/Banter.cs`, `Core/Hud.cs` |
| Tests | `ProducerTests` (8): warmth, pings, rating ×3, treat token, calm decor, hint ladders | `Tests/ProducerTests.cs` |

## Still open (recommended order)

1. **Playtest with 3–5 pairs before changing more.** Use two gamepads, and log solve times per room and how often each hint is used. The ratings now give comparable numbers.
2. ~~A second verb for the artist without tools~~: done in v0.30 (snap, fix glitches).
3. ~~Vary room shapes~~: done in v0.30, as side areas. Next step: a room built around a loop or a vertical shaft.
4. **Accessibility:** a text-size option, key rebinding, and a colour-blind check of the orange/blue pair.
5. **Voices:** short gibberish blips for Polly and Rick under the banter, Animal Crossing–style. They add a lot of character for little cost.
6. **Product name:** the build is still called "Out of Frame". Renaming it moves where saves are stored, so it's Jerry's call.
