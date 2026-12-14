# Level Design

**English** | [中文](LEVEL_DESIGN.zh-CN.md)

Status: v2 (2026-11-29), matching the built scenes in `Assets/Pipeline/Scenes`. Rules and traits are in [GAME_DESIGN.md](GAME_DESIGN.md).

Each department is a separate scene and a separate step of the production, played in order after the Getting Started practice file. Each department ends with a **review room** that chains everything it taught into one multi-step co-op puzzle. Each room asks for one piece of the department's deliverable and has a guide panel with its goal and escalating hints. Every solution below is exercised by a play-mode test.

**The kitten** (see [GAME_DESIGN.md](GAME_DESIGN.md#the-kitten-from-v026)) visits rooms 1–3 of every department after Getting Started:

| Department | Waits in a room | Between visits | Nap | Pounces |
|---|---|---|---|---|
| Modeling | 20 s | 45–60 s | 18 s | no |
| Rigging | 18 s | 40–55 s | 20 s | yes |
| Animation | 16 s | 36–50 s | 22 s | yes |
| Lighting | 15 s | 32–46 s | 22 s | yes |
| Rendering | 14 s | 28–42 s | 24 s | yes |

Reach used for layout: Polly jumps ~1.25 m up and ~2.7 m across; Rick jumps ~2.4 m up and ~5 m across.

---

## 0. Getting Started (`0_GettingStarted`): practice file
No deadline. Polly holds Grab and Rick holds Rotate, so each learns their basic tool before the real departments. Every room's panel teaches one thing with exact keys.

| Room | Teaches | Solution |
|---|---|---|
| **1 · Moving** | Moving, jumping, the two jump heights, buttons | Both hop onto a 1 m step. Only Rick can reach the high ledge, where he presses the button that opens the door. |
| **2 · Selecting and moving** | Select, drive, confirm, cancel, ghosts | Polly drives the practice block into its ghost to close the gap. |
| **3 · Hand-off** | You can't operate what you stand on; Rick's Rotate | Polly ferries Rick across a 10 m void; Rick lowers a raised bridge for Polly. |
| **4 · Undo and publish** | Deliverable progress, undo, deadline, publish pad | Polly puts the cube into its ghost; both stand on the pad. |

## 1. Modeling (`1_Modeling`): cat blockout
Polly holds **Grab, Scale, Extrude**; Rick holds nothing. Deadline 10:45 (23:47 → 01:30). Each finished part appears on a small cat blockout preview at the exit.

| Room | Goal | Solution | Why only together |
|---|---|---|---|
| **Head** | Close a 6 m gap neither can jump. | Polly grabs the head block and moves it into its ghost in the middle of the gap, where it snaps and locks. Both hop across. | Teaches select / drive / confirm / cancel and slots. |
| **Body** | Get both onto a 4 m wall. | Polly scales the body box to exactly 2.0 (its ghost), so Rick can jump from it onto the wall. On top, Rick uses an **Outliner eye switch** to show hidden steps for Polly. | Polly can't climb what she's scaling, and the switch is only reachable from the wall. |
| **Tail** | Cross an 8 m void to a 3 m exit. | Polly extrudes the tail column to 1 m, and Rick hops column → exit (+2 m). Rick shows a ledge, so Polly can go column → ledge → exit. From the exit, Polly extrudes the tail to its final 2 m height (the deliverable). | The 2 m step is too high for Polly without the ledge, and only Rick can reach the ledge's switch. |
| **Turnaround** (review) | Climb from the exit to a 7 m review deck. | Polly slides the jaw into its ghost. Rick jumps jaw → rack (4 m) and shows a plank for Polly. Polly resizes the haunch to 2.0 so Rick can climb haunch → deck, where he shows the hidden tail tip. Polly extrudes the tip to 1 m, climbs tip → haunch, extrudes the tip to its ghost (3 m) from there, then steps up twice. | Polly can't make any of the jumps or reach any deck without parts she places. Rick, who has no tools, opens every next step from ahead. All shortcuts are tested. |

## 2. Rigging (`2_Rigging`): cat rig
Rick holds **Rotate** (bones and rig controls); Polly holds nothing, but her weight assigns bone weights. Deadline 11:45 (01:30 → 03:15).

| Room | Goal | Solution | Why only together |
|---|---|---|---|
| **Spine** | Bridge an 8 m void. | The spine bone stands upright. Rick poses it flat (its ghost), and both walk across. A see-through barrier on the far edge clears only when the spine matches. | Teaches posing. The barrier stops anyone jumping off a half-posed spine into the next room. |
| **Leg** | Reach a 3 m shelf. | Rick raises the thigh to −30°. The shin is **constrained** (no weights) until Polly stands on its orange weight pin; then Rick poses it +30° so the chain becomes a ramp with a flat end. | Rick alone can shortcut from the thigh tip, but Polly needs the full pose, and the pose needs her weight. |
| **Tail** | Cross a 14 m void. | Polly steps onto the tail. Rick turns the **tail control** widget, a copy-rotation constraint, swinging the tail 180° and carrying Polly across. On the landing, Polly's weight on a pin shows two islands, which only Rick can jump. | Rick can't ride what he operates, and the islands only exist while Polly stands on her pin. |
| **Pounce** (review) | Get both to the den with the whole foreleg posed. | The tibia has no weights until Polly stands on the pin **in the den**, so Rick first swings Polly over on the whip (control ring). Then Rick poses the femur flat, walks out to its tip and poses the tibia flat. | Order is forced: whip → pin → femur → tibia. The den is 7 m from the femur tip and the whip is 6 m to the side (tested). The whip doesn't lock, so it can always fetch Polly again. |

## 3. Animation (`3_Animation`): walk cycle
Polly holds **Grab** (pose); Rick holds **Insert Keyframe**. A shared timeline (frames 1–48, ping-pong, 1 s hold at each end) is run with in-scene buttons that either artist can press: go to start, play/pause, go to end. A keyed object follows the timeline on every frame change; an un-keyed pose is lost. Deadline 13:45 (03:15 → 05:00).

| Room | Goal | Solution | Why only together |
|---|---|---|---|
| **Two Keys** | Cross a 10 m void. | Rick keys the carrier at frame 1 and jumps to frame 48. Rick rides while Polly slides the carrier across, then hops off and keys frame 48 from the far side. Play: Polly rides the playback over. | Polly can never ride what she grabs, so only animation can carry her. |
| **Lift and Paw** | Climb 5 m and cross a 6 m gap. | Key the lift low at frame 1 and high at frame 48. Key the paw at the exit side at frame 1 and at the shelf at frame 48, so at frame 48 the lift is up while the paw waits at the shelf. | Phases must line up; keys in the wrong phase don't match the ghosts. Rick keys poses he can only reach by riding what Polly moves. |
| **Relay** | Cross 18 m. | Paw A: frame 1 at the deck, frame 48 in the middle. Paw B: frame 48 in the middle, frame 1 at the far deck. Ride A, hop sideways onto B during the hold at frame 48, and ride B to the end. | Opposite phases plus a timed hand-off; Rick reaches the far poses only by riding. |
| **Cycle** (review) | Get both 5 m up to the ridge, with the hoist and the stride keyed. | Key the hoist low at frame 1. At frame 48, Rick rides it while Polly raises it, then keys it from the **perch** (which has its own timeline buttons), and keys the stride beside the perch. Polly rides playback up to the perch. At frame 1 she slides the stride to the ridge with Rick aboard; he keys it there. Play: Polly boards the stride during the hold at 48 and rides it over. | Nobody keys what they stand on, and Polly can only pose what she can reach, so every key needs the right place and frame. The ridge is out of jump range from everywhere (tested). |

## 4. Lighting (`4_Lighting`): lit shot
Only lit geometry is real: lit tiles are solid, unlit tiles are ghosts. Polly holds **Grab** (slides lamps on rails); Rick holds **Rotate** (aims lamps). Polly casts a shadow and Rick doesn't. The level is dark. Deadline 13:45 (05:00 → 07:00).

| Room | Goal | Solution | Why only together |
|---|---|---|---|
| **Key Light** | Cross a 12 m bridge of light-only tiles. | Polly slides the lamp to the end of its rail and Rick aims it down the bridge. A light probe on the bridge approves the key test. | From the rail start, no aim lights the whole bridge (tested), and nobody can slide and aim at once. |
| **Exposure** | Get through a door. | The door opens only while its sensor is **in shadow**. Polly stands in the beam, and Rick slips through and switches the lamp off from inside, so the door stays open for Polly. | Rick casts no shadow, and Polly can't hold the shadow and walk through at the same time. |
| **Three-Point** | Light the cat with key, fill and rim at once. | Rick aims the fill at a light-only stair tile to climb to the rim ledge, then aims the rim at the cat. The fill must then turn to the cat, so the stair goes dark. Polly slides the low key lamp and Rick aims it, with **Polly out of the key beam**, or her shadow spoils it. | Ordering (the fill first lights a path), plus shadow discipline. |
| **Golden Hour** (review) | Cross a two-part light-only bridge, light the hero cat, and get through the stage door. | One sun on a rail along the bridge (range 12 m). Rick crosses first. Polly **sends the sun ahead** and Rick **turns it back** to light her way, once per half. From the terrace Rick aims it at the cat. Polly's shadow covers the door sensor (clear of the cat's light) while Rick goes through and holds the door. | No setting lights both halves (swept at 0.5 m × 2.5°). If both cross together, nobody can reach the sun (tested). |
| **The Tower** (finale) | Climb a round 13 m shaft, floor by floor, and publish from the roof. | **Modeling floor:** Polly slides the crate into its ghost; Rick climbs it to the mezzanine and shows her the hidden step. **Rigging floor:** Polly stands on the weight pin; Rick poses the ramp bone to 30° and walks up to the gallery. **Lighting floor:** Polly, back on the floor, slides the work light left so Rick can jump to the second ledge, then right as he climbs. From the roof Rick turns the pendant's ring to follow Polly round all six ledges. | With the pendant at its start no work-light stop lights Rick's whole climb, and no setting of both lights lights Polly's (swept at 0.5 m × 2.5°). Neither light is in reach from a ledge (tested). |

## 5. Rendering (`5_Rendering`): final frame
Only what the render sees is real: clipped or out-of-frame geometry is culled. Polly holds **Grab** (camera dolly, clip slider, props); Rick holds **Rotate** (camera pan, clip dial). Polly shows up in renders and Rick never does. Deadline 13:45 (07:00 → 08:59).

| Room | Goal | Solution | Why only together |
|---|---|---|---|
| **Clip Range** | Cross 12 m where only a 5 m clip window exists. | Polly's slider walks the window forward under Rick. On the far side, Rick's dial (the last control moved wins) walks it under Polly. | Whoever walks can't move the window. |
| **Frustum** | Cross a diagonal path that exists only inside the dolly camera's frame. | Alternate setups: Polly dollies while Rick walks, then Rick pans while Polly walks. | No single setup frames the whole path, but every neighbouring pair can be framed (both tested). |
| **Final Frame** | Render the commercial. | Polly moves the bowl and the MEOW-MUNCH can next to the cat, Rick pans the film camera onto the group, and Polly leaves the shot. Rick presses **Render**, and the frame must hold for 4 s. | Polly would appear in the commercial; Rick is invisible to the render. If Polly walks in, the render fails. |
| **Turntable** (review) | Cross where each tile exists only inside the clip range **and** the camera frame. | Every step takes two operations from the partner. Rick crosses first, with Polly working the clip slider and the dolly. Polly parks the camera mid-rail, then Rick works the clip dial and pans her across. The camera is remote (worked from anywhere in the room); the clip controls are not. | The 3.5 m clip window never covers more than two tiles, and the frame covers about three, so each step needs both adjusted (tested). |

Publishing Rendering saves `MEOW-MUNCH_final.blend` and delivers it at 08:59.

---

## Adding or changing a room
1. Edit the department's method in `Assets/Pipeline/Scripts/Editor/Factory.cs`, using helpers from `Kit.cs`.
2. Run **Pipeline ▸ Build Departments**.
3. Add or adjust a play-mode test for the new solution and for any shortcut that must stay impossible.
4. Commit with a new version and changelog entry.
