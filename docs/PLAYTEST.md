# Playtest notes and known issues

**English** | [中文](PLAYTEST.zh-CN.md)

Problems found while playing. Add new ones at the top of the table, with a screenshot in `docs/playtest/` if you have one. When an issue is fixed, change its status to **Fixed in vX.Y.Z**.

| # | Found | Tested on | Where | What happened | Expected | Screenshot | Status |
|---|---|---|---|---|---|---|---|
| 17 | 2026-12-14, TongLin (playtest with players) | v0.33.1 + TongLin's fixes (local) | Lighting ▸ Three-Point, The Tower (every lamp) | **The lamps' light is hard to see**: in the dark rooms only a faint pool shows, so players couldn't tell where a lamp points or how far it reaches. In the Tower, after sliding the work light, only some ledges appeared and it wasn't clear why. | Players can see each lamp's beam. | [17-lamp-not-visible.png](playtest/17-lamp-not-visible.png), [17-tower-work-light.png](playtest/17-tower-work-light.png) | **Fixed (TongLin, v0.34.0).** See the note below. |
| 16 | 2026-12-14, TongLin (playtest with players) | v0.33.1 + TongLin's fixes (local) | Lighting ▸ Golden Hour (seen from the department's start) | **The stage door's billboard was smashed by the cat paw as the level loaded**, under the department card, before anyone had touched the door. | The door stays shut until the players open it, and the paw smash happens then. | [16-stage-door-at-load.png](playtest/16-stage-door-at-load.png) | **Fixed (TongLin, v0.34.0).** See the note below. |
| 15 | 2026-12-14, TongLin (playtest with players) | v0.33.1 + TongLin's fixes (local) | Animation ▸ Relay | With one artist on each deck (18 m of void between them), **the two were too far apart to move**. | Each artist can move on their own deck. | — | **Fixed (TongLin, v0.34.0).** See the note below. |
| 14 | 2026-12-14, TongLin (playtest with players) | v0.33.1 + TongLin's fixes (local) | Animation ▸ Relay | **Paw B couldn't be keyed at frame 1** (at the far deck): Polly, riding paw A, was carried back by "go to start", and Rick on the deck couldn't reach the far end (over 15 m). | Both paws can be keyed in a way players find. | [14-relay-paw-b.png](playtest/14-relay-paw-b.png) | Open |
| 13 | 2026-12-14, TongLin (playtest with players) | v0.33.1 + TongLin's fixes (local) | Animation ▸ Lift and Paw | The lift was up at the shelf with Rick on it, and **Polly was stuck on the floor**: she can't jump 5 m, and she couldn't select the lift to bring it down, because it was more than 3.5 m above her. With no key holding it low, the timeline didn't bring it down either. | A lift left up by mistake can be brought back down. | [13-lift-out-of-reach.png](playtest/13-lift-out-of-reach.png) | **Fixed (TongLin, v0.34.0).** See the note below. |
| 12 | 2026-12-14, TongLin (playtest with players) | v0.33.1 + TongLin's fixes (local) | Animation ▸ Two Keys (every timeline) | The three timeline buttons don't say which is which: **go to start and go to end have the same diamond icon**, and the prompt only says "Enter · use". Players pressed the wrong one and keyed the wrong frame. | Players can tell frame 1 from frame 48 before pressing. | [12-timeline-buttons.png](playtest/12-timeline-buttons.png) | **Fixed (TongLin, v0.34.0).** See the note below. |
| 11 | 2026-12-14, TongLin (playtest with players) | v0.33.1 + TongLin's fixes (local) | Rigging ▸ Tail | After the tail carried Polly over, **the two artists were too far apart to move**: Polly couldn't reach the weight pin on the landing, and without it Rick's islands don't appear, so **Rick had nowhere to jump**. | Polly can reach the pin wherever Rick waits on the shelf. | [11-tail-leash.png](playtest/11-tail-leash.png) | **Fixed (TongLin, v0.34.0).** See the note below. |
| 10 | 2026-12-14, TongLin (playtest with players) | v0.33.1 + TongLin's tutorial cursor (local) | Modeling ▸ Turnaround (review) | **Bug.** Polly **can't jump up** onto the raised box (the Haunch / tail-tip boxes by the rack). After **undo**, the box **stayed at the height** it had been changed to. | Polly can climb the box she's meant to climb, and undo puts it back (or the room explains why it stays). | [10-turnaround-undo.png](playtest/10-turnaround-undo.png) | **Fixed (TongLin, v0.34.0).** See the note below. |
| 5 | 2026-12-14, TongLin (playtest with players) | v0.33.1 + TongLin's tutorial cursor (local) | Getting Started ▸ 1 · Moving | **Bug/visual.** After the door shatters, a **translucent ghost of the whole door** (14 × 4 × 1 m) stays where it stood, so it looks as if the door is still half there. Cause: `Kit.Hidden` gives every switchable object a ghost while it's hidden, meant to show what a switch would bring back. The door starts shown (`startVisible`), so once opened its ghost has nothing to tell. (The mint strip under it is the *Warm-up* checkpoint, a separate thing.) | Nothing left where the door was. | [05-door-ghost.png](playtest/05-door-ghost.png), [05-door-strip.png](playtest/05-door-strip.png) | **Fixed (TongLin, v0.34.0).** See the note below. |
| 4 | 2026-12-14, TongLin (playtest with players) | v0.33.1 + TongLin's tutorial cursor (local) | Modeling ▸ Body | **Guidance.** **Nothing tells players where the box goes** (the cardboard box, a movable part dressed by `KitSkin`). Same cause as #3: since v0.32 the target isn't drawn, and the tip only names the spot in words. | Players can see where a part goes, as the tutorial's 3D cursor (#3) now shows for its cube. | [04-floating-box.png](playtest/04-floating-box.png) | **Fixed (TongLin, v0.34.0).** See the note below. |
| 3 | 2026-12-14, TongLin | v0.33.1 (local, Simplified Chinese) | Getting Started ▸ 4 · Undo and publish | There is **no sign of where the cube goes**. The tip says "the far corner by the cat", but since v0.32 the target isn't drawn, and while Polly pushes, the cat and that corner are **off screen**. The X/Y readout doesn't say which way to push either. | The tutorial, the first place that teaches moving a part to a spot, shows where the spot is. | [03-tutorial-cube-target.png](playtest/03-tutorial-cube-target.png) | **Fixed (TongLin, v0.34.0).** See the note below. |
| 2 | 2026-11-30, TongLin | v0.17.0 + TongLin's unreleased art (local) | Rigging ▸ Tail (the room after Spine; the tail Rick swings with the blue control ring) | After the tail swing was finished (*Tail (done)*), **Polly accidentally fell off**. Rick then tried to swing the tail back for her, but the game said **"That part is finished and locked."**, so Polly had no way back across and the level was **stuck**. | A finished part shouldn't strand an artist: either the tail can still be swung back while an artist is left behind, or falling puts Polly back on a reachable spot. (Not yet checked whether Undo, Ctrl+Z / Backspace, brings the room back.) | [02-tail-locked.png](playtest/02-tail-locked.png) | **Fixed in v0.19.0.** See the note below. |
| 1 | 2026-11-29, TongLin | v0.12.0 (local) | The room in the screenshot (a bridge Rick poses) | After Polly climbed up, **neither artist could be seen** on screen, and **Rick could not pose the bridge back**, so the room could not be continued. | Both artists stay in frame, and Rick can still pose the bridge (or undo brings the room back). | [01-bridge.png](playtest/01-bridge.png) | **Fixed in v0.17.0.** See the note below. |

## Notes on fixed issues

**#17 (Lighting ▸ every lamp).** A stage lamp is only a Unity spot light, with no visible beam, and the Lighting rooms are dark on purpose.
- **Fix:** `LevelLightBeams` (art layer) puts a faint cone in front of every stage lamp: the lamp's own range and cone angle (exactly what `StageLamp.Illuminates` tests), in the light's colour, fading from the bulb to nothing at the end of its range. It turns with the lamp, shows only while the lamp is on, has no collider or shadow, is on the camera's see-through list, and switches off with K. Opacity is `LevelLightBeams.Opacity` (0.16).
- The cone ignores walls (the floor pool still shows what's really blocked).
- **Follow-up (2026-12-15):** in a second Play run the beam showed solid magenta and hid Key Light's bridge ([17-beam-magenta.png](playtest/17-beam-magenta.png)). The project skips the domain reload on entering Play mode, so the beam material, kept in a static field, survived as a destroyed object; `??=` doesn't see Unity's destroyed objects as null, so the beams were given a dead material. Now checked with `== null` (and the same for two glow materials in `KitSkin`).
- **The Tower is by design:** the light-only ledges exist only where light reaches, and the work light lights the next one or two. Polly slides it along as Rick climbs. The beam now shows which ledges it reaches.

**#16 (Lighting ▸ Golden Hour).** The stage door opens while its sensor is in shadow, and the sun starts at the rail's start, out of range of the sensor (12 m). So the door counted as open from the first frame, and `LevelBillboard` played its paw smash on load.
- **Fix:** a sensor can wait for its first light (`ShadowSensor.armOnFirstLight`): until a lamp has lit it once, it leaves its door as built (shut). Golden Hour's stage door now stays shut until Rick has aimed the sun at the terrace; then Polly's shadow opens it, and the paw smash plays at that moment. Exposure's sensor gets the same flag (its lamp lights it from the start, so it arms at once; it only rules out a flicker on load). Set in `Factory.cs` and `4_Lighting.unity`.
- This changes the stage door's logic before the sun reaches the terrace (it used to stand open): tell Jerry.
- **Test:** `LightingTests.Playtest16_DoorsStayShut_UntilTheirSensorIsFirstLit`.

**#15 (Animation ▸ Relay).** Same cause as #11: the 17 m leash. The decks are 18 m apart, so one artist per deck was always past it.
- **Fix:** the room allows **30 m** while both artists are in it (`Room.leash`, as in #11), enough for anywhere on both decks. Set in `Factory.cs` and `3_Animation.unity`.
- **Test:** `AnimationTests.Playtest15_RelayLetsTheArtistsBeOnOppositeDecks`.

**#13 (Animation ▸ Lift and Paw).** Parts can be operated from at most 3.5 m above or below (`Selectable.MaxVertical`), and the lift rises 5 m.
- **Fix:** a part can have its own vertical reach (`Selectable.verticalReach`, used by `ToolBelt` and `InReach`). The lift's is **6 m**, for both Polly's move and Rick's keyframe, so from the floor Polly can pull a lift left up there back down (and Rick can key it). Every other part keeps 3.5 m. Set in `Factory.cs` and `3_Animation.unity`, so no rebuild is needed.
- **Then, the real fix: the lift comes keyed low at frame 1** (`Animated.pinStart`), and that key can't be replaced (keying it at frame 1 says "Already keyed at frame 1: pose it and key it at frame 48"). So "go to start" always brings it down, and Polly can press it herself from the floor buttons. Reaching the lift from below was hard in play: the floor ends just short of it, and the nearby timeline buttons took the selection.
- **The intended order** (the room's hints): Rick keys the lift low at frame 1; go to end (frame 48); Polly raises it with Rick on it; Rick keys it high at frame 48 from up there; then from the shelf he goes to frame 1, the lift comes down for Polly, and play (the timeline ping-pongs) carries her up.
- **Tests:** `AnimationTests.Playtest13_PollyCanBringTheLiftDown_FromTheFloor` and `Playtest13_LiftIsKeyedLowAtFrame1_SoGoToStartAlwaysBringsItDown`.

**#12 (Animation ▸ timeline buttons).**
- **Colour:** go to start takes the first frame's onion-skin colour (coral, `Palette.OnionFirst`) and go to end the last frame's (periwinkle, `OnionLast`), the convention Animation already used for its key-pose ghosts. Play/pause stays as it was (mint while playing).
- **Labels:** a small pill over each button: "Frame 1", "Play / pause", "Frame 48", in the button's colour, so it works for colour-blind players too. It's hidden while an artist is aiming at that button, so it doesn't sit under the prompt.
- **Prompt:** aiming at a button says what it does ("Enter · jump to start") instead of "Enter · use" (`Hud.Verb`).
- All texts were already in the eight language tables. Runtime only, no scene rebuild.
- **Test:** `AnimationTests.Playtest12_StartAndEndButtons_LookDifferent_AndSayWhatTheyDo`.

**#11 (Rigging ▸ Tail).** The artists may be at most 17 m apart (horizontally). The weight pin is at (−3, 61); Rick at the tail control (5, 42) is about 20 m away, and from the back of the shelf up to 28 m. Only from the front-left corner of the shelf was it within reach, and nothing told players that.
- **Fix:** a room can allow a longer leash (`Room.leash`), used only while both artists are in that room. Tail allows **28 m**, so Polly reaches the pin from anywhere Rick stands on the shelf. Everywhere else it stays 17 m. The camera already pulls back as far as needed to keep both in frame (up to 48 m). Set in `Factory.cs` and in `2_Rigging.unity`, so no rebuild is needed.
- **Test:** `RiggingTests.Playtest11_PollyWalksOntoThePin_WhileRickIsAtTheTailControl` (Jerry's Tail test puts Polly on the pin directly, which skips the leash).

**#4 (Modeling ▸ Body, and every room).** Nothing showed where a part goes. Targets stay hidden, as Jerry decided in v0.32, but a stuck pair can now **buy them with time**.
- **T (pad: left trigger)** shows the ghost of every unfinished part in the room the artists are in: slots and Animation's key poses (`TargetHint`, `Slot.Reveal`, `KeyCheck.Reveal`).
- It costs **0:30 of the deadline** (`Stage.AddBonus(−30)`), and is free where there's no deadline (the tutorial). With less than 0:35 left it's refused.
- Each ghost goes again once its part is in place, and comes back if undo reopens the part. Once a room's targets are bought, T does nothing more there.
- Under the room panel a line offers it: "T show the target · −0:30". The line goes once there's nothing left to show. New texts are in all eight languages.
- **Test:** `GuideFreeTests.BuyingTheTarget_ShowsThisRoomsGhosts_CostsTime_AndGoesWhenDone`.

**#5 (Getting Started ▸ Moving).** The opened door left its translucent ghost (14 × 4 × 1 m) behind.
- **Fix** (`Visibility`): only things that start hidden show a ghost while hidden (Rick's plank, steps, ledges, the tail tip), because there it shows what a switch brings back. Things that start shown and get hidden (`invert`: the tutorial door and Lighting's two doors) leave nothing behind. Runtime only, no scene rebuild.
- **Test:** `GuideFreeTests.OpenedDoor_LeavesNoGhost_HiddenPartsKeepTheirs`.

**#10 (Modeling ▸ Turnaround).** Two problems on top of each other:
- **A trap:** the tail tip is a stepping stone first. Polly raises it to 1 m, climbs it onto the haunch, then raises it to 3 m. Since v0.32 it locked the moment it reached 3 m, so a Polly who raised it straight up from the rack (3 m deck) was left 2–3 m below both boxes, with no way up (she jumps about 1 m).
- **Undo couldn't get out of it:** the tip is hidden until Rick shows it, and a hidden object isn't in `Selectable.All`, so the room's autosave didn't include it. Undo unlocked the tip but couldn't put its height back.

**Fix:**
- The tail tip **never locks** (`lockOnMatch: false`, like Modeling's tail column, which is also a stepping stone first). It still counts as done at 3 m. Changed in `Factory.cs` and in `1_Modeling.unity`, so no rebuild is needed.
- **Autosaves keep hidden parts** (`Stage.Autosave`): every part that has been enabled at least once (`Selectable.Seen`), shown or hidden. This applies to every department.
- Left alone: the room's text still says "Every part must lock into place" (changing it needs a scene rebuild and all eight language tables).

**Test:** `ModelingTests.Playtest10_TipRaisedFromTheRack_StaysMovable_AndUndoPutsItBack` replays the case: autosave with the tip hidden, raise it from the rack to 3 m, lower it to 1 m, raise it again, undo.

**#3 (Getting Started ▸ Undo and publish).** The cube's target is its rail's far-left corner, (−5, 1.5, 60): readout X −1.00, Y +8.00 from where it starts. Nothing on screen showed it.
- **Fix:** a **3D cursor** on the floor at the target (`Assets/Art/Levels/Scripts/TutorialCursor.cs`), like Blender's: a dashed ring with an ink crosshair through it.
  - Polly's orange and cream, not Blender's red: coral means "you can use this", and Polly is the one who moves the cube.
  - It breathes gently, faster once the cube is "almost" there. It disappears when the cube locks and comes back if undo reopens the part.
  - It marks a spot on the floor instead of drawing the part, so v0.32's no-guides rule still holds for the departments: the cursor is in the tutorial only. The room intro already frames the target, so the cursor is shown there on entry, and holding C shows it any time.
- **Not changed:** the tip text, `Factory.cs` and the scenes; the cursor is added at runtime by the art layer, like `KitSkin`. `GuideFreeTests` checks only the slots' own ghosts, so it still passes.

**#1 (Rigging ▸ Spine).** Reproduced with an automated test. Rick half-poses the spine (about 45°), Polly runs up it, jumps off the tip and lands in the next room, about 17 m from Rick.
- **Cause:** the game camera was **orthographic**. The project began from Unity's 2D template, whose camera is orthographic, and the level builder never switched it to perspective. The view was stuck at about 10 m tall, so the camera's zoom-to-fit did nothing, and once the artists split that far apart both left the screen. Rick could still pose the bone; he just couldn't be seen to walk back to its joint. This affected every department, not only v0.12.0.
- **Fix:**
  - The camera is perspective again (forced at start as well as in the level builder).
  - Its zoom uses the real frustum, including depth.
  - When the artists split across rooms, it frames both rooms.
  - Anything between the camera and an artist is drawn shadows-only, so walls and raised bones can't hide them.
- **Tests:** `RiggingTests.Playtest1_SplitAcrossRooms_BothStayInViewAndSpineStillPoses` replays this case, and `CameraTests` checks every department's camera.
- Undo (Ctrl+Z / Backspace) still puts a room back if it's ever left in a bad state.
- **v0.18.0 follow-up:**
  - **Shortcut closed:** the shortcut that caused it (jumping off a half-posed spine into the next room) is closed. A see-through barrier at the far edge clears only when the spine matches its ghost.
  - **Wider camera test:** `CameraTests` now sweeps every room of every department. It places the two artists at about 18,000 pairs of walkable spots up to the 17 m leash apart, and checks that both are fully on screen and not hidden.

**#2 (Rigging ▸ Tail).** Reproduced with tests, two ways:
- **Case 1:** Polly crosses, then falls off the landing.
- **Case 2:** Polly falls before reaching the landing while the tail still finishes.

**Causes:**
- A fall always sent the artist back to the room's start, behind the finished tail.
- Undo only restored *unfinished* objects, so the locked tail survived it and the room stayed stuck for good.

**Fix:**
- A fall now returns the artist to where they last stood safely (case 1: back on the landing). That's solid, non-moving ground that still exists, with the room start as a fallback.
- Undo now **reopens** parts finished since the autosave (case 2: the tail unlocks and swings back, and the room can be solved again). Parts finished before the autosave stay finished.
- After a fall, the status bar suggests Undo.

**Tests:** `RiggingTests.Playtest2_FallAfterCrossing_ReturnsToTheLandingNotTheStart`, `Playtest2_StrandedBehindLockedTail_UndoReopensTheRoom` and `UndoKeepsPartsFinishedBeforeTheAutosave`. This applies to every department; Animation's keyed motions reopen the same way.

## How to report

- **Where:** department and room (e.g. Rigging ▸ Spine).
- **Steps:** what each artist did, in order.
- **What happened** and **what you expected**.
- **Version:** the tag you were on (bottom of the CHANGELOG, or `git describe --tags`).
