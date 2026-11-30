# Playtest notes and known issues

**English** | [中文](PLAYTEST.zh-CN.md)

Problems found while playing. Add new ones at the top of the table, with a screenshot in `docs/playtest/` if you have one. When an issue is fixed, change its status to **Fixed in vX.Y.Z**.

| # | Found | Tested on | Where | What happened | Expected | Screenshot | Status |
|---|---|---|---|---|---|---|---|
| 2 | 2026-11-30, TongLin | v0.17.0 + TongLin's unreleased art (local) | Rigging ▸ Tail (the room after Spine; the tail Rick swings with the blue control ring) | After the tail swing was finished (*Tail (done)*), **Polly accidentally fell off**. Rick then tried to swing the tail back for her, but the game said **"That part is finished and locked."**, so Polly had no way back across and the level was **stuck**. | A finished part shouldn't strand an artist: either the tail can still be swung back while an artist is left behind, or falling puts Polly back on a reachable spot. (Not yet checked whether Undo, Ctrl+Z / Backspace, brings the room back.) | [02-tail-locked.png](playtest/02-tail-locked.png) | **Fixed in v0.19.0.** See the note below. |
| 1 | 2026-11-29, TongLin | v0.12.0 (local) | The room in the screenshot (a bridge Rick poses) | After Polly climbed up, **neither artist could be seen** on screen, and **Rick could not pose the bridge back**, so the room could not be continued. | Both artists stay in frame, and Rick can still pose the bridge (or undo brings the room back). | [01-bridge.png](playtest/01-bridge.png) | **Fixed in v0.17.0.** See the note below. |

## Notes on fixed issues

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
