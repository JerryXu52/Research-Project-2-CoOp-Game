# Game Design

**English** | [中文](GAME_DESIGN.zh-CN.md)

Status: v4 (2026-11-29). This version replaces every earlier mechanic; versions up to v0.9.0 used a different, *Pode*-derived approach and are kept only in the git history. The rooms are detailed in [LEVEL_DESIGN.md](LEVEL_DESIGN.md), and the characters, cat and brand in [CHARACTERS.md](CHARACTERS.md).

## 1. Premise
**Polly** (she, the studio's modeler) and **Rick** (he, rigger and animator) are finishing a TV commercial for **MEOW-MUNCH**, a fictional cat food brand, in **Blender**. The star is a small dark grey cat. The night before the client's deadline, Blender freezes and pulls them into the file.

The only way out is to finish the commercial from the inside: **Modeling → Rigging → Animation → Lighting → Rendering**. Each department is one level, and each level's job is to produce that department's real deliverable and **publish** it to the next. When the final frame renders, the file is saved and delivered, and they are out.

There is no villain, only the **deadline**. Every department has a time budget. What happens when it runs out is a setting (§8b): by default Blender "crashes" and recovers the last autosave with two more minutes from the client. In crunch mode, Blender closes without saving and the department starts over.

## 2. Core logic: department hand-off
The whole game rests on one idea taken from how real pipelines work: **whoever owns the department holds its tools, and the other artist has to live in the scene being built.**

- **Tools are Blender's modal operations.** An artist stands near an object and presses Act to select it.
  - From then on, their stick drives the object live, the way Blender drives a transform after you press G, S, E or R.
  - Act confirms the operation and Jump cancels it, putting the object back.
  - The status bar shows a Blender-style readout (`Move X +2.00`, `Extrude 9.00 m`, `Pose shin 30°`).
- **While operating, the operator stands still,** and **can't operate the object they are standing on.** This is the source of every co-op puzzle: the operator can carry, lift, swing or reveal things for the partner, but never for themselves.
- **Every room adds part of the deliverable.** A ghost shows the required result (a part's pose, a key's position, a lit subject, a framed shot).
  - When the work matches, it snaps exactly into place, locks and turns green.
  - The level can only be **published** when the whole deliverable is done and both artists stand on the publish pad.
- **Instant actions** (switches, keyframes, timeline buttons, Render) happen on Act without taking over the stick.
- **Reach** is measured to the nearest part of an object, so standing next to any part of a long platform or bone works, not only next to its pivot. Bones posed through a control ring can only be posed through it.
- **Who's driving:** while an artist controls an object, it turns their colour (**orange for Polly, blue for Rick**) and goes back to its own colour when they confirm or cancel.

![Polly drives a block (orange); Rick poses a bridge (blue)](art/operator-colours.png)

### Who holds what

| Department | Polly holds | Rick holds | The deliverable |
|---|---|---|---|
| Modeling | Grab, Scale, Extrude | nothing (traverses) | cat blockout: head, body, tail |
| Rigging | nothing (her weight) | Rotate (bones, rig controls) | cat rig: spine, leg, tail |
| Animation | Grab (pose) | Insert Keyframe | walk motions keyed to ghosts |
| Lighting | Grab (slide lamps) | Rotate (aim lamps) | lit shot: key test, three-point on the cat |
| Rendering | Grab (dolly, clip slider, props) | Rotate (pan, clip dial) | test renders and the final frame |

Either artist can always use switches, timeline buttons and the Render button.

## 3. The artists' traits come from what they became

| | **Polly**: a mesh | **Rick**: an armature |
|---|---|---|
| Body | Heavy; jumps ~1.25 m up and ~2.7 m across | Light; jumps ~2.4 m up and ~5 m across |
| Weight | Presses weight pins (assigns bone weights) | Too light for pins |
| Light | **Casts a shadow** (blocks lamps) | **Casts no shadow** |
| Render | **Shows up in renders** | **Never renders** |

These traits are the puzzle levers in the later departments:
- Only Polly's shadow can cover an exposure sensor, but it can also spoil the cat's key light.
- In the final frame Polly must leave the shot she composed, while invisible Rick presses Render.

## 4. Fairness and difficulty
- **Undo** (Ctrl+Z, Backspace or the pad's View button) returns the room to the last autosave:
  - It **reopens** anything finished since then (unlocks it and puts it back).
  - It restores every unfinished object and puts both artists at the room's start.
  - So a room can never soft-lock.
- An autosave happens when both artists enter a later room.
- **Air walls:** every edge over the void works like an invisible wall. You can't walk off (you slide along the edge), and a jump off the side of the level stops at the edge; jumps toward something you could land on, and drops onto lower floors, still work.
- **Falling** into the void (a jump that falls short) puts only that artist back where they **last stood safely**: solid ground that doesn't move by itself, checked to still be there. If there's none, they go to the room's start.
  - Someone who has already crossed is never sent back behind a finished, locked part.
  - The status bar points to Undo after a fall.
- **Harder than the earlier demo:**
  - Tight jumps.
  - Real deadlines (10¾–13¾ minutes per department).
  - A **review room** at the end of every department that chains all of its mechanics into one multi-step puzzle with forced ordering (no shortcuts, tested).
  - Puzzles that need several hand-offs.
  - Timing (playback, moving clip ranges, renders that must hold).
  - Ordering problems, such as a light that must first reveal a path and then turn to the cat.
- Each puzzle's no-shortcut property is checked by automated tests. For example, the lamp can't light the whole bridge from the wrong rail spot, and no single camera setup frames the whole frustum path.

### The kitten (from v0.26)
The commercial's star, the small dark grey kitten, has wandered into the file too, and wants attention. It's a disruption that the pair handles together: one keeps working while the other wrangles the kitten.
- **Visits:** every so often it pops into the room the artists are in (a puff, a meow and a "!"), then hops over to make mischief. The camera keeps it in frame.
- **Nap:** it curls up on a part the artists can operate. Nobody can select that part while it sleeps there.
- **Pounce** (from Rigging on): it jumps onto an artist's head. That artist walks at 55 % speed and can't jump.
- **Shoo:** walk up to it (2.6 m, or anywhere you could reach the part it sleeps on) and press act. Act shoos before it selects anything. You can't shoo a kitten off your own head: your partner has to.
- **Fair play:**
  - The first room of every department is kitten-free, and it waits after the artists enter a room (20 s in Modeling down to 14 s in Rendering).
  - It never touches finished parts, parts being operated, parts an artist stands on, or instant buttons.
  - It gets bored and leaves by itself (naps 18–24 s, rides 8 s), and undo, a fall or the deadline send it away. So it costs time but can never lock a room.
  - It has no collider: it never blocks a path, a light or a sensor.
- **Difficulty curve:** the gap between visits shrinks from 45–60 s (Modeling) to 28–42 s (Rendering), and naps get longer. Deadlines grew by 45 s to pay for it.

## 5. Camera
One shared viewport camera (`ShotCamera`):
- frames both artists **and** whatever is being operated;
- zooms to fit them, within each room's minimum and maximum distance;
- looks slightly ahead of where they're moving and keeps its focus inside the current room;
- blends angle, focus and zoom with critically damped smoothing, so room changes are one smooth move;
- never loses an artist: if they split across rooms it frames both rooms, and it zooms past the room's preferred distance when that's needed;
- draws anything between the camera and an artist shadows-only, so walls and raised bones can't hide anyone.

Each room sets its own yaw and pitch, so every room reads as a deliberate shot. The artists can't split up further than 17 m, which keeps both in view.

## 6. Interface
Blender's layout wearing a **MEOW-MUNCH theme**, in the colours of the poster backdrop: deep plum bars and cards, cream text, lavender for secondary text, a coral highlight, mint for "done" and butter-yellow for keyframes and warnings. Everything is rounded and flat, like the poster.
- **Top bar:** a paw and the file name, then one rounded workspace tab per department. The current one is a coral pill; finished ones are plum.
- **Status bar:**
  - what each artist is targeting or operating, with their keys;
  - autosave and undo messages;
  - the timeline frame (in Animation) as a pill that turns butter-yellow while playing;
  - the deliverable's progress as paw prints that fill in coral (e.g. `Cat rig 2/3` with two coral paws);
  - the story clock in a pill, which turns butter-yellow, then red.
- **Title card** at the start of each department: a plum card with a coral rim and paws, showing its name, the deliverable and the due time.

![Title card](art/style-title-card.png)

### Guidance
Players are never left guessing what to press:
- **Getting Started** is a practice department with no deadline. It's played before Modeling.
- **Room panel** (top left, H toggles it):
  - Shows the room's goal and a first tip.
  - Escalates: a second, more direct hint after about 40 s and a third after about 80 s if the room isn't solved.
  - Shows "done" when the room's deliverables are finished.
- **Floating prompts:**
  - Above the object an artist can use, with their key (e.g. `E · move`).
  - Above an object being operated: the live readout plus which keys drive, confirm and cancel.
  - Name tags with each artist's keys, in the tutorial only (v0.33; before, also the first 20 s of every level).
- **Why it didn't work:** pressing Act without a valid target shows a short explanation above the artist:
  - "Only Polly can move in this department."
  - "You can't operate what you're standing on."
  - "This bone has no weights yet."
  - "That part is finished."
  - "Get a little closer (about 0.8 m more)." or "That's too high up from here: climb up closer to it."
- **Controls card:** shown while Tab or F1 is held, and at the start of the tutorial. It lists both artists' keys and the tools each holds in this department.

## 7. Look
Everything sits in one flat, outlined illustration with the poster backdrop and the characters:
- **Palette** (`Core/Palette.cs`) is sampled from the poster:
  - set: lavender walls with cream tops, plum posts and rails, and coral for anything you can operate;
  - ghosts: translucent cream, turning mint when done.
- **Ink outlines:** solid pieces of the set get a plum outline (`Core/InkOutline.cs`), drawn like the characters' outlines.
  - The thickness stays constant while pieces are scaled or extruded.
  - Outlines hide with their object, so ghosts never look solid.
- **Light:** a warm print light, a warm-neutral fill so cream stays cream, and soft shadows. Coloured props have a little self-light so they read as print.

![Before and after](art/style-before-after.png)

**Set dressing** (`Core/Decor.cs`):
- a halftone-dot print on walkable floors;
- stepped undersides below platforms;
- department-themed floating props with a slow bob and spin.

It has no colliders, so it never changes a puzzle, and the camera fades it like any occluder.

![Set dressing](art/set-dressing.png)

Placeholder art still follows the pipeline from blockout to finished:

| Department | Look |
|---|---|
| Modeling | lavender-and-cream blockout; editable objects coral; ghosts translucent cream |
| Rigging | blue-grey bones with joint spheres; glowing blue rig-control rings; orange weight pins with red/orange lamps |
| Animation | cream animatable platforms with a yellow keyframe diamond; onion-skin ghosts (warm = frame 1, cool = frame 48) |
| Lighting | a dark stage; warm spot lamps; lit tiles solid, unlit tiles ghosts; the cat's eyes glow when the shot is approved |
| Rendering | cream frustum lines from a plum film camera with a coral lens; cream render tiles; the MEOW-MUNCH palette on the bowl and can |

## 6b. Title, pause and progress
- **Title screen** (`00_Title`):
  - The file's name over the drifting MEOW-MUNCH poster.
  - **Continue** (the first unpublished department), **New game**, **Chapters**, **Settings**, **Quit**.
- **Chapters:** each department is a chapter.
  - A chapter opens once the previous one is published.
  - Finished chapters show a coral paw and the best clock time they were delivered at.
  - Shift+U unlocks every chapter, for playtesting.
- **Pause** (Esc or the gamepad's Start/Menu button):
  - The world and the deadline clock freeze.
  - Options: resume, undo to the room's start, restart the department, controls, settings (music and sound-effect volume, mute), title screen.
- **Progress and settings** are saved (`Core/Progress.cs`). Tests use a separate save prefix.
- **Transitions:** scenes fade through plum with a spinning paw. After the last department the game returns to the title.
- **Menus** work with either player's keys, any gamepad or the mouse.

![Chapters and pause](art/menus.png)

## 7b. Sound
All audio is synthesised in code (`Core/Sfx.cs`, `Core/Music.cs`), so there are no audio files to license.
- **Sound effects** in the music's pentatonic key, for:
  - jumping and landing;
  - select, confirm and cancel;
  - the "why it didn't work" bubble;
  - switches, keyframes, timeline buttons and Render;
  - a part snapping into place, a weight unlocking a bone;
  - undo, falling, a new hint;
  - the last-minute deadline tick;
  - publishing and failing.
- **Music:** a gentle loop per department (pad, plucked arpeggio, bass), with its own key, tempo and progression. Lighting is a hushed minor and Rendering is bright. It fades out on publish or fail.
- **Particles** (`Core/Fx.cs`): a sparkle ring when a part matches its ghost, dust on landing, a puff on a fall, confetti on publish.
- **M** mutes; **-** and **=** change the volume.

## 8b. Benchmark-review additions (v0.28)
These came out of the review against commercial co-op puzzle games ([BENCHMARK_REVIEW.md](BENCHMARK_REVIEW.md)).
- **Room intro:** the first time the artists walk into a room, the camera widens for 3.2 s to take in the room's goals (ghosts, probes, checkpoints, the publish pad). A department's first room holds 2 s longer, under the title card.
- **Survey:** hold **C** (pad **Y**) to frame the whole room.
- **Hints on request:** the goal and first tip show at once. Later hints become available at 40 s and 80 s as before, but they wait behind a pulsing "hint ready · H" badge until someone presses **H** (pad **LB**). Settings: *on request* or *automatic*.
- **Deadline modes** (Settings):
  - **Studio** (default): at the deadline Blender crashes, the room goes back to its autosave (like undo, so anything finished before it stays finished), and the client grants +2:00. A "Crash recovered" card shows.
  - **Relaxed:** no limit; the story clock still runs.
  - **Crunch:** the department starts over (the rule before v0.28).
- **Treats:** a golden MEOW-MUNCH treat is hidden off the main path in every room (21 in all, one of them in practice). Touching one picks it up. A found treat sends a visiting kitten off to eat it, and the next visit waits at least 35 s longer. Treats are saved and counted on the HUD, the chapter list and the end card. Found ones show as faded outlines in later runs.
- **High five:** standing side by side, both artists press act with nothing to use. Pressing act alone next to your partner invites one.
- **Banter:** Polly (the senior modeler: dry, a bit impatient) and Rick (the rookie rigger: eager, jokey) talk in speech bubbles when a department opens, when a room is solved, when the kitten first appears, when time runs short, after a fall, on a high five and on publishing. Over the night they become partners. Settings: *Chatter on/off*.
- **End card:** after Rendering is published, the title screen first shows *your commercial* (the final frame as the players composed it, captured when the render finishes, without Rick, who never renders), the night in numbers and the credits.

## 8c. Producer-review additions (v0.29)
From [PRODUCER_REVIEW.md](PRODUCER_REVIEW.md).
- **Hint ladders:** after a department's first room, tip 1 points at what matters, tip 2 gives the key insight and tip 3 the steps.
- **Warmer / colder:** while a part is operated, its ghost warms from cream to mint as it nears the target. It pulses, and the HUD says "almost!", within 2.5× the tolerance.
- **Ping:** Polly Q, Rick / or Right Ctrl, pad RB. It marks the part, button, publish pad or treat the artist faces (12 m, about 55° either side), or the floor ahead. A diamond in the artist's colour shows for 4 s, with an edge tag when it's off screen. One ping per artist.
- **Client rating:** each delivery earns 1–3 paws: delivered, on time (no crash recovery; in relaxed mode, within the deadline) and every treat in the department. The best is kept and shown on the publish card, the chapter list and the end card (out of 15).
- **Set dressing** uses one calm department tone. Blue, orange and coral belong to gameplay.

## 8d. Room shapes and the assistant (v0.30)
**Room shapes.** Every department room has a side area that changes its floor plan:

| Department | Room 1 | Room 2 | Room 3 | Room 4 |
|---|---|---|---|---|
| Modeling | raised balcony (2.2 m, Rick only) | sunken bay | L-shaped deck | lookout off the review deck |
| Rigging | two-step terrace (Polly can climb) | yard with a hole and a strip round it | sunken bay off the landing | steps up to a nap shelf |
| Animation | raised terrace | sunken bay | L-shaped deck | crest above the ridge |
| Lighting | L-shaped deck | sunken bay | set with a pit and an outside strip | sunken bay in front of the stage |
| Rendering | raised terrace | sunken bay | off-stage wing (somewhere to stay out of shot) | L-shaped deck |

**Placement rule:** a new shape never sits within jumping range of a gap or a goal ledge it could short-cut. That range is about 5.7 m for Rick and 3 m for Polly, more from higher up. Raised shapes go at the back of start decks or on decks the players have already reached. Sunken shapes can go anywhere.

**The assistant.** In Modeling Rick holds no tools; in Rigging, Polly. Elsewhere both hold tools, and whoever isn't operating is the assistant. Two verbs, both on act:
- **Snap:** when the partner's part is "almost" in its ghost (within 2.5× tolerance), the assistant presses act within 3.2 m to snap it home. The operator can't snap their own part, so it's a real hand-off: "I'll get it close, you snap it".
- **Fix the file glitch:** one per room, flickering, themed per department, mostly in the side areas. +10 s on the deadline each, which also counts towards "on time" in relaxed mode. Where one artist has no tools, only that artist can fix them.

The shapes give the assistant somewhere to go while the operator works, and the glitches give them a reason to go there.

## 8h. Playtest changes (v0.34)
- **Targets for time:** targets stay hidden (8f), but T (pad: left trigger) shows the current room's unfinished targets for 0:30 of the deadline (free without one).
- **Leash:** artists may be 17 m apart; rooms whose solution splits them further allow 22–30 m.
- **Golden Hour:** the stage door stays shut until the sun first lights its sensor.
- **Lift and Paw:** the lift comes keyed low at frame 1, and that key can't be replaced.

## 8g. Languages (v0.33)
Settings → Language: English (US), English (UK), 简体中文, 繁體中文, 한국어, Français, العربية, Italiano. The first launch follows the system language. The game's text is written in US English and translated only as it's drawn, so everything a player reads in a room (goal, tips, part names, prompts, messages, chatter) appears in the chosen language. Names (Polly, Rick, MEOW-MUNCH) and key names stay as they are. Chinese and Korean use a rounded typeface to match the game's soft, sticker-like UI; every language keeps the same panel sizes.

The key guides over the artists' heads ("WASD · Space jump · E act") are tutorial only from v0.33. Later departments rely on the controls card (hold Tab) and the prompts over objects.

## 8f. No see-through guides (v0.32)
Targets are no longer drawn: there are no slot ghosts, key-pose ghosts or onion skins. Where this document says "ghost", read "target".
- **One fixed place:** the part locks the moment it reaches its pose while being moved. It snaps exactly into place and the operation ends; there's nothing to confirm. Two-part slots lock each part as it arrives.
- **Repeated movement:** the tail column, the whip and keyed objects never lock.
- **Finding targets:** size, height and angle targets are found by moving until the part clicks into place. Gap fillers go in the middle of their gap, and the hints say the rest. The "almost!" readout and the assistant's snap still help.
- **Undo** puts back parts that locked since the autosave.

## 8e. The Tower, Lighting's finale (v0.31)
A round 13 m shaft after Golden Hour, open toward the camera. Each floor uses a different craft, and the publish pad is on the roof:
1. **Modeling floor (0 → 3 m):** Polly slides a crate into its ghost. Rick climbs it to the mezzanine and shows Polly a hidden step (step, crate, mezzanine).
2. **Rigging floor (3 → 6 m):** the ramp bone is unweighted until Polly stands on its pin. Rick poses it to 30° to reach the gallery.
3. **Lighting floor (6 → 13 m):** six light-only ledges spiral round the wall. Nobody can steer a light from a ledge, so each artist lights the other's climb:
   - **Rick first.** Polly slides the floor work light along its rail to keep the ledges ahead of him lit. He skips the first ledge and jumps 2 m at a time.
   - **Polly second.** From the roof, Rick turns a ring that swings the hanging pendant round the shaft, keeping her ledge lit while the next one comes on.

**Rules (tested):** with the pendant still at its start, no work-light stop lights Rick's whole climb. No setting of both lights lights Polly's. Neither light is in reach from the gallery or the ledges.

## 8. Story beats in the clock
The status-bar clock runs over each department's budget:

| Department | Clock |
|---|---|
| Modeling | 23:47 → 01:30 |
| Rigging | 01:30 → 03:15 |
| Animation | 03:15 → 05:00 |
| Lighting | 05:00 → 07:00 |
| Rendering | 07:00 → 08:59 |

Publishing Rendering delivers the commercial at 08:59.

## 9. Code map

| Area | Files (`Assets/Pipeline/Scripts`) |
|---|---|
| Artists | `Core/Avatar.cs`, `Tools/ToolBelt.cs` |
| Operations | `Tools/Selectable.cs`, `Grabbable.cs`, `Scalable.cs`, `Extrudable.cs`, `Rotatable.cs` |
| Moving geometry | `Core/Motion.cs` (target pose + point velocity, bone chains via `follow`) |
| Level flow | `Core/Stage.cs` (deadline, autosave, undo, publish), `Core/Room.cs`, `World/PublishPad.cs`, `World/Void.cs` |
| Deliverables | `World/Slot.cs`, `Animation/KeyCheck.cs`, `Lighting/LightTarget.cs`, `Rendering/ReachZone.cs`, `Rendering/RenderShot.cs` |
| World pieces | `World/Switch.cs`, `Visibility.cs`, `WeightPlate.cs`, `Constraint.cs`, `Powered.cs` |
| Animation | `Animation/Timeline.cs`, `Animated.cs`, `TimelineButton.cs` |
| Lighting | `Lighting/StageLamp.cs`, `LitSurface.cs`, `ShadowSensor.cs` |
| Rendering | `Rendering/RenderCam.cs`, `ClipWindow.cs`, `FramedSurface.cs` |
| Camera, UI | `Core/ShotCamera.cs`, `Core/Hud.cs`, `Core/Palette.cs`, `Core/UiSkin.cs` (rounded cards, pills, paw icon), `Core/InkOutline.cs` |
| Level building | `Editor/Kit.cs`, `Editor/Factory.cs` (menu **Pipeline ▸ Build Departments**) |
| Guidance | `Core/Guide.cs` (panel, prompts, feedback, controls card), `Core/RoomGuide.cs` (per-room text) |
| Tests | `Assets/Pipeline/Tests` (59 play-mode tests) |
