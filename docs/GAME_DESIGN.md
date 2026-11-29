# Game Design: the Pipeline story

**English** | [中文](GAME_DESIGN.zh-CN.md)

Status: design draft v3 (2026-11-29).
- v2 named the characters Polly and Rick, set the game inside Blender, replaced any antagonist with a deadline, and made a cat the star of the short.
- v3 fixes Polly as a female modeler and Rick as a male rigger and animator, gives them the Blender brand orange and blue, bases the cat's look on the cat from *Flow*, and names the client **MEOW-MUNCH**.
- Full character sheets, three look options and the logo are in **[CHARACTERS.md](CHARACTERS.md)**.

## 1. Premise
**Polly** and **Rick** are two animators at a small studio. Polly is the studio's modeler and Rick is its rigger and animator. They're making a **TV commercial for MEOW-MUNCH**, a cat food brand, in **Blender**, and its star is a small dark grey cat. The client's deadline is tomorrow morning. Late at night, Blender freezes while Polly is merging the scenes, and the two of them are pulled into the open file.

The commercial is still unfinished. The cat is a rough blockout with no armature, no animation and no lights, and not a single frame has been rendered. The only way out is to **take the shot through the whole production pipeline from the inside**:

**Modeling → Rigging → Animation → Lighting → Rendering**

Each stage is one level, and one of Blender's workspaces. When the final frame renders, it becomes a door, and Polly and Rick wake up at their desks with the finished commercial playing.

**There is no villain. The enemy is the deadline** (section 3.5). If the deadline arrives before they escape, the file is never saved, and they are erased along with everything in it.

**The core metaphor:** inside Blender, each animator becomes one half of a working character.
- **Polly becomes a mesh**: form, weight and surface, but unable to move without help.
- **Rick becomes an armature**: bones and controls that can move, but are invisible in the render.

A mesh without an armature can't move; an armature without a mesh can't be seen. That is the symbiotic co-op (the *Pode* idea) in the language of 3D production, and it is the emotional arc of the story: two people who work very differently learn that the commercial needs both of them. Their names are puns on what they become: **Polly** = polygon, **Rick** = rig.

## 2. Characters

| | **Polly** (P1), the mesh | **Rick** (P2), the armature |
|---|---|---|
| As an animator | **She** is the studio's **modeler**: patient, precise, a perfectionist | **He** is the **rigger and animator**: quick, restless, likes to improvise |
| Colour | **Blender orange `#E87D0D`** | **Blender blue `#265787`** (rim `#4D8FD6`) |
| In Blender | A chunky low-poly figure, like the default cube that grew limbs. Visible edges, flat shading, an origin dot at the feet. Selected-object **orange outline**. Human traces: the animator's headphones as two extruded cylinders | A skeleton of Blender-style octahedral bones with circular control shapes, in **pose-mode blue**. Human traces: the animator's hoodie hood drawn as a curve |
| Body | Heavy, slow, small hop | Light, fast, high jump |
| Physics | **Solid**: collides, weighs down heavy plates, pushes blocks, casts a shadow | **Weightless**: too light for heavy plates, casts **no shadow**, **not shown in the render** (like an armature in Blender) |
| Node fluid (see 3.2) | **Sinks** into it and walks in the layer below | Can't touch it: Rick gets wired into the node tree and reverts to the last autosave |
| Home verbs | **Extrude**, **Move** | **Draw Curve**, **Constrain** |
| Personality in play | Holds positions, anchors, carries weight | Scouts ahead, reaches high places, works the controls |

Both can climb curves. Neither can finish a single room alone.

**Why the traits come from the story:**
- A mesh has volume and mass, so Polly is heavy, sinks, casts shadows and shows up in renders.
- An armature is just bones and transforms, so Rick weighs nothing, casts no shadow and never shows up in a render.
- Their abilities are the tools of their real jobs, borrowed from Blender's own commands (Extrude, Move, Child Of / IK constraints, the Timeline, lights, Render).

## 3. Rules that hold everywhere

### 3.1 Look and UI: Blender's interface, made physical
The whole game uses **Blender's default dark theme** as its palette. The world looks like you're standing inside the 3D Viewport.

| Element | Colour (approx.) | Use |
|---|---|---|
| Viewport background | dark grey gradient `#3D3D3D` → `#2B2B2B` | sky / backdrop |
| Floor grid | grey lines, **red X axis** `#FF3352` and **green Y axis** `#8BDC00` | the ground of every level |
| Panels and headers | `#303030` / `#1D1D1D`, text `#E6E6E6` | menus and the in-world UI |
| Polly orange (Blender brand) | `#E87D0D` (UI selection orange `#FFA028` for highlights) | Polly, Polly's tool icons |
| Rick blue (Blender brand) | `#265787` (rim/glow `#4D8FD6`; UI accent `#4772B3`) | Rick, Rick's tool icons, the timeline playhead |
| Gizmo axes | X red, Y green, Z blue `#2890FF` | push directions, the light gizmo |
| Node socket colours | geometry teal `#00D6A3`, float grey, vector purple `#6363C7`, colour yellow `#C7C729`, shader green `#63C763` | the Node layer and its cables |
| Keyframes | white / yellow diamonds | animation platforms |
| Warning / error | red `#E53D3D` | the deadline in its final minutes |

**Interface (menus and the little HUD there is), styled like Blender:**
- **Title screen = Blender's splash screen.** The menu sits on a splash image of the commercial's cat, with "New file / Recent files" as "New game / Continue".
- **Level select = the workspace tabs** across the top: `Modeling · Rigging · Animation · Lighting · Rendering`. Unfinished stages are greyed out.
- **The status bar** at the bottom of the screen is the only permanent HUD: the **deadline clock** on the right, and messages like `Autosave: room_02` on the left.
- **Pause = a pie menu** (Blender's radial menu): Resume, Revert to autosave, Workspaces, Settings, Quit.
- **Info reports**: short Blender-style messages for story beats ("Merged 1 mesh", "Armature bound to Cat_body").

**Puzzles still give no prompts** (the *Pode* rule). Everything you need to know is in the world itself:

| Cue | Meaning |
|---|---|
| A **tool icon** on the floor, drawn in Blender's toolbar style (extrude, curve, keyframe, light, camera) | An ability spot. It lights up only when the right character stands close, in that character's colour (Polly orange, Rick blue). |
| **Node cables** in socket colours | Which switch drives which object. |
| A **move gizmo** (red/green/blue arrows) on a block when Polly is next to it | The block can be pushed, and along which axes. |
| **Wireframe** geometry | Exists but isn't solid yet (unlit, unrendered). |
| **Missing faces** (holes with black backfaces) | A hazard: falling through sends you back to the autosave. |
| **Motion paths** and **onion-skin ghosts** | Where an animated object will go. |

*Note:* we take Blender's colours and layout as inspiration, but draw our own icons and art, and don't use the Blender logo.

### 3.2 Two layers: the Viewport above, the Node editor below (the *River Tails* idea)
Pools of translucent teal **node fluid** (the colour of a Geometry socket) sit in the floor. Above is the **Viewport**, the world as you see it. Below is the **Node editor**, where the node trees behind everything live: nodes, sockets and noodles (the cables between nodes).

- Polly is heavy enough to sink into the Node layer and walk among the nodes. Plugging a noodle into a socket changes something in the Viewport: it raises a bridge, opens a gate or raises the fluid level.
- Rick can't enter, so Rick works above, and reads what Polly does below by following the cables.
- Each level's Node layer looks like the matching Blender editor: Geometry Nodes in Modeling, constraint links in Rigging, Graph Editor curves in Animation, the Shader editor and light linking in Lighting, the Compositor in Rendering.

### 3.3 Failing is "Revert to autosave"
- Each room is a self-contained **diorama**, and entering one **autosaves**. The camera glides to the room's fixed framing, and the status bar briefly shows `Autosave: room_02`.
- Falling into a missing face, Rick touching node fluid, or getting crushed **reverts** that character: a short rewind with a scrubbing sound, then it pops back at the room's start.
- `R` reverts the whole level.

### 3.4 Camera
The camera is a fixed high-angle **perspective viewport** per room, close to isometric. It frames both players and glides smoothly between rooms, like an artist orbiting the view. In Rendering, the gameplay camera and the commercial's render camera finally line up.

### 3.5 The deadline (no villain)
The deadline is the only pressure, and it is what can end the world.

- **What it means:** the client's delivery time. If it arrives with the file unsaved and unrendered, Blender closes without saving, and everything in the file is lost: the cat, the set, Polly and Rick.
- **How it shows:**
  - The status bar clock counts toward it.
  - Every level has a wall clock somewhere in the set.
  - As time runs low, the world starts **purging**: unused data at the edges of the level fades to wireframe and disappears (like Blender's "Purge Unused Data").
- **How it plays, fair but tense:**
  - The puzzle rooms are **untimed**. Thinking is never punished, and the clock only moves forward a set amount when you finish each room and level, so the story advances.
  - The **last room of each level is a "deadline run"**: a purge wall slowly sweeps in from behind, and the two of them have to solve a short sequence while moving ahead of it.
  - Being caught by the purge **reverts to that room's autosave**. It's never a game over, so the threat stays in the story rather than in punishing the players.
  - In Rendering, the final render bar races the clock to the last second.
- **Ending:** the render finishes with seconds to spare. In the real world the commercial is delivered on time. The deadline was never a villain, just the thing that made them work together.

## 4. The five levels

> **The room-by-room plan for the official version, with a style concept per level, is in [LEVEL_DESIGN.md](LEVEL_DESIGN.md) and replaces the sketches below.**

Each level **teaches one new verb per character**, and **each level's output becomes the next level's world**. The commercial's **cat** is in every level:

| Level | The cat appears as |
|---|---|
| Modeling | a blockout |
| Rigging | a body lying across the bone field, with its tail and whiskers as landscape |
| Animation | a giant animated cat walking across the set |
| Lighting | a lit centrepiece |
| Rendering | the star of the final frame, eating from the food bowl |

### Level 1: Modeling, "The Blockout"
- **World:** Blender's grey viewport and floor grid, half-built primitives, unfinished faces, and the cat's blockout in the distance. The client's product (a MEOW-MUNCH can) is also a blockout prop.
- **New verbs:**
  - Polly **Extrude**: pulls a floor face up into a pillar or steps.
  - Polly **Move**: pushes blocks along the grid, one unit at a time.
  - Rick **Draw Curve**: draws a Bézier curve up a wall, which both can climb.
- **Rooms:**
  1. **The Default Cube:** where they arrive, next to a familiar grey cube. Rick reaches a ledge and draws a curve down for Polly.
  2. **Extrude Yard:** Rick stands on a face, and Polly extrudes it to lift Rick to a high shelf.
  3. **Deadline run, "Merge by Distance":** missing faces split the islands, and Polly pushes blocks into the holes for Rick while the purge wall closes in. The exit is the last open face of the cat's head. Standing on it merges the vertices, the mesh becomes whole, and the cat gets its ears.
- **Story beat:** they work out where they are, see the clock, and realise the unfinished commercial is their only way out.

### Level 2: Rigging, "The Bone Field"
- **World:** the cat's mesh lies across the level like a landscape. Its bones float above it, circular control shapes ring its legs and tail, and the floor shows Blender's weight-paint gradient (red = follows the bone, blue = stays still).
- **New verbs:**
  - Rick **Constrain**: Rick steps into a control circle, and the linked bone copies Rick's movement (like a Child Of constraint). Moving swings a huge leg or the tail, which Polly rides, but Rick has to stay on the control, so they commit to roles.
  - Polly **Weight**: on red weight-paint areas, Polly's weight bends the bone. Standing on the tail lowers it into a bridge. Heavy plates return as "pose locks".
- **Node layer introduced:** the first node-fluid pool. Polly sinks in and reconnects a constraint node. Rick can't follow and has to read the cables.
- **Rooms:**
  1. **The Paw:** Rick constrains the paw to swing Polly across.
  2. **The Spine:** Polly dives to reconnect the spine. Each vertebra rises from the fluid as a stepping stone for Rick.
  3. **Deadline run, "Bind to Armature":** both hold their marks while the cat snaps into its rest pose, then run along its back ahead of the purge.
- **Story beat:** the cat can move. They start to see why each of them became what they did.

### Level 3: Animation, "The Timeline"
- **World:** a set built on a giant Timeline: frame numbers along the floor, keyframe diamonds as platforms, motion paths and onion-skin ghosts. The rigged cat, now giant, plays its walk cycle toward the food bowl.
- **New verbs:**
  - Polly **Scrubs**: the playhead (in Blender's blue) is a heavy block on the timeline track. When Polly pushes it, everything animated in the room jumps to that frame: platforms, a swinging tail, the cat's paws.
  - Rick **Inserts Keys / Plays**: on a keyframe icon Rick records an object's pose, and on a play icon the animation loops in real time while Rick times the crossing.
- **Node layer:** the Graph Editor. The pool floor is made of F-curves, and Polly walks below them to flatten a handle, so a platform eases in slowly enough for Rick.
- **Rooms:**
  1. **Frame by Frame:** Polly scrubs and Rick crosses the paused platforms.
  2. **The Walk Cycle:** they ride the cat's paws in a loop, and Rick chooses when to play.
  3. **Deadline run, "Ease Out":** Polly fixes the curve below while Rick makes the final leaps, ahead of the purge.
- **Story beat:** they argue about timing. Then the cat's walk cycle, half Polly's model and half Rick's animation, shows they work best together.

### Level 4: Lighting, "The Light Rig"
- **World:** a dark set, as in Solid view with the lights off. Only lit surfaces are real; unlit geometry is a wireframe ghost that you fall through. Blender-style lights (point, spot, area) have visible cones. The cat and the product can are the centrepiece.
- **New verbs:**
  - Rick **Aims Lights**: on a light icon, Rick rotates a light to its next angle. Wireframe platforms inside the cone turn solid and shaded.
  - Polly **Casts Shadow**: some surfaces are shadow catchers that are solid only while in shadow. Polly stands in the beam, and **Polly's shadow becomes Rick's bridge**. Rick casts no shadow, so only Polly can do this.
- **Node layer:** the Shader editor and light linking. Polly unplugs a light from an object so that it stops lighting a barrier.
- **Rooms:**
  1. **Key Light:** aim the light to build a path.
  2. **Shadow Bridge:** Polly holds the beam while Rick crosses Polly's shadow.
  3. **Deadline run, "Three-Point":** key, fill and rim light must all point at the cat, which takes both players and a light-linking dive, with the purge closing in.
- **Story beat:** the set finally looks like the commercial they pitched. The clock turns red.

### Level 5: Rendering, "The Final Frame"
- **World:** the finished, fully shaded set: a cosy kitchen, the cat and its bowl. The commercial's camera stands over it with its frustum drawn as lines. Render tiles sweep across the floor.
- **New verbs:**
  - **Render passes:** a camera icon switches between the **Combined pass** and the **Wireframe pass**. Combined-only geometry is solid for Polly, and Wireframe-only geometry is solid for Rick. The player who isn't moving does the switching.
  - **Tiles:** rendered tiles become final and solid, while waiting tiles are wireframe. Players move with the sweep.
  - **Bind (finale):** Rick climbs into Polly, and they **parent into one character**. P1 moves and P2 poses (jumping, reaching). Mesh and armature are finally one, like the finished cat.
- **Rooms:**
  1. **Passes:** pass-switching puzzles.
  2. **The Tile Run:** keep up with the render tiles.
  3. **The Hero Shot:** the bound pair carries the final pose to the camera mark beside the food bowl, while the render bar and the deadline clock race each other. Seconds before the deadline, the last tile finishes. The final frame (the cat, the bowl, the product) becomes a door.
- **Ending:** Polly and Rick wake at their desks. The file says `Saved`, the commercial plays, and the email to the client goes out at 08:59. Credits roll over the commercial.
- **Story beat:** for Rick to be seen, Rick has to be inside Polly; for Polly to move, Polly needs Rick. The finale is the theme turned into a mechanic.

## 5. Progression at a glance

| Level (Blender workspace) | Polly gains | Rick gains | Node layer | Output |
|---|---|---|---|---|
| 1 Modeling | Extrude, Move | Draw Curve | none yet (holes = missing faces) | the cat's finished mesh |
| 2 Rigging | Weight (bends red zones) | Constrain | constraint links | the rigged cat |
| 3 Animation | Scrub the playhead | Insert Keys / Play | Graph Editor F-curves | the walk cycle |
| 4 Lighting | Cast Shadow | Aim Lights | Shader editor / light linking | the lit set |
| 5 Rendering | (bound with Rick) | Switch passes | Compositor | the final frame → exit |

Abilities carry forward, so later rooms mix verbs from earlier levels. Every level ends with a deadline run.

## 6. Mapping to the current demo code
The current 3-level greybox already has most of the basic mechanics; they need renaming and re-skinning more than rewriting.

| Now in code | Becomes |
|---|---|
| `Character.Stone` / `Character.Sprout` | Polly / Rick |
| `AbilitySpot` (stone glyph / seed glyph) | Blender-style tool icons in orange / blue |
| `PoweredMover` pillar | Extrude |
| `VineGrowth` + `Climbable` | Draw Curve |
| `PushBlock` | Move (adds the gizmo cue); in level 3, the playhead block |
| `WaterVolume`, `Floater` | Node fluid and floating nodes |
| Underwater valve (`AbilitySpot` under water) | Node socket |
| `PressurePlate (heavy)` | Pose lock |
| `KillZone`, respawn | Missing faces, Revert to autosave |
| `Room` + `CoopCamera` | Viewport framing + autosave |
| `LevelManager` OnGUI title/controls | Blender-style splash, workspace tabs, status bar |

New systems still to build:

| System | Level | Rough design |
|---|---|---|
| `BlenderTheme` (ScriptableObject) | all | A single source for the palette in 3.1, used by materials, UI and the level builder. |
| `DeadlineClock`, `PurgeWall` | all | The clock advances per room and level; in deadline-run rooms, a wall moves forward and reverts any player it touches. |
| `StatusBarUI`, `PieMenu`, `WorkspaceTabs` | all | UI Toolkit screens in Blender's style. |
| `ConstraintControl` | 2 | While Rick stands in the ring, a target `KinematicMover` copies Rick's displacement (with a scale and limits). |
| `WeightZone` | 2 | A hinged platform that tilts toward Polly's weight. |
| `TimelineTrack` | 3 | Push-block position → `t` in [0, 1] → every `Keyframed` object samples its keys at `t`. |
| `PlayToggle` | 3 | Loops `t` over time; onion-skin ghosts are static copies at later keys. |
| `LightCone`, `LitSurface`, `ShadowCatcher` | 4 | A cone check plus a raycast from the light: solid when lit, or solid when the ray hits Polly. |
| `RenderPass` | 5 | A global toggle that enables each pass's colliders and renderers. |
| `TileSweep` | 5 | Tiles that switch from wireframe to solid on a schedule. |
| `Bind` | 5 | Merges both players into one controller with split input. |

## 7. Suggested build order
1. Set up `BlenderTheme` and re-skin the current demo with it. Rename Stone/Sprout to Polly/Rick.
2. Rebuild the current levels as Level 1 (Modeling) and Level 2 (Rigging, with the Node layer). Add `DeadlineClock` and `PurgeWall` so the deadline runs exist from the start.
3. Build the Blender-style UI: splash screen, workspace tabs, status bar, pie menu.
4. Build `TimelineTrack` for Level 3, then `LightCone` / `ShadowCatcher` for Level 4.
5. Build Level 5 last (`Bind` is the most complex system). A simpler fallback finale: Polly stands on the camera mark while Rick presses Render.
6. Add tests per mechanic as before, then playtest each level with classmates.

## 8. Still open
- Which look for Polly and Rick: version A, B or C in [CHARACTERS.md](CHARACTERS.md) (B recommended).
- The cat's name.
- How strict the deadline should feel: confirm that puzzle rooms stay untimed and only deadline runs have a sweeping wall.
