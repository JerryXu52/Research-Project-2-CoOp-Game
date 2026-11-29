# Game Design: the Pipeline story

**English** | [中文](GAME_DESIGN.zh-CN.md)

Status: design draft (v1, 2026-11-29). Character names, level names and story details are working titles.

## 1. Premise
Two animators are working late on their short film the night before it's due. One of them crashes the software while merging the scene, and both are pulled into it. The film is still unfinished: the hero character is a blockout, it has no rig, no animation, no lights, and it has never been rendered.

The only way out is to **push the shot through the whole production pipeline from the inside**:

**Modeling → Rigging → Animation → Lighting → Rendering**

Each stage is one level and one "department" of the software. When the final frame renders, the frame becomes a door, and the two animators wake up at their desks with the finished film playing.

**The core metaphor:** inside the software, each animator becomes one half of a working character.
- One becomes a **mesh**: form, weight and surface, but unable to move on its own.
- The other becomes a **rig**: structure and motion, but invisible to the renderer.

A mesh without a rig can't move; a rig without a mesh can't be seen. That is the symbiotic co-op (the *Pode* idea) expressed in the language of 3D production, and it is also the story's emotional arc: two people who work very differently learn that the film needs both of them.

## 2. Characters

| | **Poly** (P1), the mesh | **Rig** (P2), the skeleton |
|---|---|---|
| Who they were | The animator who models: patient, precise, a perfectionist | The animator who rigs and animates: quick, restless, improvises |
| What they became | A chunky low-poly figure, like the default cube that grew limbs. Visible edges, flat shading, a little "pivot" dot at the base. Traces of the human: the animator's headphones as two extruded cylinders | A skeleton of joints (spheres and bones) with control curves around it, like a rig in X-ray view. Traces of the human: a hoodie hood drawn as a NURBS curve |
| Body | Heavy, slow, small hop | Light, fast, high jump |
| Physics | **Solid**: collides, weighs down heavy plates, pushes blocks, casts a shadow | **Weightless**: too light for heavy plates, casts **no shadow**, **invisible to the render camera** |
| Graph fluid (see 3.2) | **Sinks** into it and walks in the layer below | Can't touch it: the curves get pulled into the graph and Rig reverts to the last autosave |
| Home verbs | **Extrude**, **Translate** | **Draw Curve**, **Constrain** |
| Personality in play | Holds positions, anchors, carries weight | Scouts ahead, reaches high places, operates controls |

Both can climb curves. Neither can finish a single room alone.

**Why these traits come from the story, not just from balance:**
- A mesh has volume and mass, so Poly is heavy, sinks, casts shadows and shows up in renders.
- A rig is only transforms and curves, so Rig weighs nothing, casts no shadow and never shows up in a render (riggers hide their joints before rendering).
- Their abilities are the tools of their former jobs.

## 3. Rules that hold everywhere

### 3.1 No UI prompts: the software is the language
There's no HUD and no text tips. All cues are things a 3D artist already knows, drawn into the world:

| Cue | Meaning |
|---|---|
| A **tool icon** on the floor (extrude, curve, key, bulb, camera) | An ability spot. It lights up only when the character who can use it stands close, in that character's colour (Poly orange, Rig blue). |
| **Dashed connection lines** (like the node editor) | Which switch drives which object. |
| A **translate gizmo** (red/green/blue arrows) appears on a block when Poly is next to it | That block can be pushed, and along which axes. |
| **Wireframe** geometry | Exists but isn't solid yet (unlit, unbaked, unrendered). |
| **Missing faces** (holes with a black backface edge) | A hazard: falling through returns you to the autosave. |
| **Motion-path dots** and **onion-skin ghosts** | Where an animated object will go. |

### 3.2 Two layers: the Viewport above, the Graph below (the *River Tails* idea)
Pools of translucent cyan **graph fluid** sit in the floor. Above is the **Viewport**, the world as you see it. Below is the **Graph**, where the connections behind everything live: nodes, sockets and cables.

- Poly is heavy enough to sink into the Graph and walk among the nodes. Plugging a cable into a socket (a node-socket glyph) changes something in the Viewport: it raises a bridge, opens a gate or raises the fluid level.
- Rig floats on nothing and can't enter; it has to work above and read what Poly does below through the dashed lines.
- Each level's Graph has the look of that department: shape history nodes in Modeling, constraint nodes in Rigging, animation curves in Animation, a light-linking editor in Lighting, render passes in Rendering.

### 3.3 Failing is "Revert to autosave"
- Each room is a self-contained **diorama**, and entering a new one **autosaves**. The camera glides into its fixed framing, and a small "saving" disk icon spins in the corner of the room itself, not the screen.
- Falling into a missing face, Rig touching graph fluid, or getting crushed **reverts** that character: a short rewind with a time-scrub sound, then it pops back at the room's start.
- `R` reverts the whole level.

### 3.4 The camera
The camera is a fixed high-angle **perspective viewport** per room, close to isometric. It frames both players and glides smoothly when they cross into the next room, like an artist tumbling the camera. In Rendering, the gameplay camera and the film's render camera finally line up (see level 5).

## 4. The five levels

Each level **teaches one new verb per character**, and each level's **finished output becomes the next level's world**. The film's hero is the same model all the way through: a blockout in Modeling, a body lying across the Skeleton Yard in Rigging, a giant walking in Animation, a lit set piece in Lighting and the star of the final frame.

### Level 1: Modeling, "The Blockout"
- **World:** a grey viewport with an endless grid. Half-built primitives and unfinished faces. The hero is a rough blockout in the distance.
- **New verbs:**
  - Poly **Extrude**: on an extrude icon, pull a face of the floor up into a pillar or a set of steps.
  - Poly **Translate**: push blocks along the grid, snapping one unit at a time.
  - Rig **Draw Curve**: on a curve icon, draw a curve up a wall, which both can climb.
- **Rooms:**
  1. **Primitive Shelf:** Rig jumps onto a ledge that Poly can't reach, then draws a curve down for Poly.
  2. **Extrude Yard:** Rig stands on a floor face, and Poly extrudes it to lift Rig onto the high shelf.
  3. **Close the Mesh:** missing faces separate the islands. Poly pushes blocks into the holes so Rig can cross. The exit is the last open face of the hero's blockout. When both stand on it, it **merges**, the model becomes watertight, and the level ends.
- **Story beat:** they realise where they are, and that the film's blockout is the "map" out.

### Level 2: Rigging, "The Skeleton Yard"
- **World:** the hero model lies across the level like a landscape. Joints float above it, control curves ring its limbs, and the floor shows a skin-weight heat map (red = follows the bone, blue = stays still).
- **New verbs:**
  - Rig **Constrain**: Rig steps into a control circle and the linked bone copies Rig's movement (a parent constraint). Moving Rig swings a huge arm or leg that Poly rides, but Rig has to stay on the control while doing it, so the two of them commit to roles.
  - Poly **Weights**: on a heat-map floor, Poly's weight bends the red zones. Standing on a finger or a tail lowers it into a ramp or a bridge, and the heavy plates return as "pose locks".
- **Graph layer introduced:** the first graph-fluid pool. Poly sinks into the constraint graph and reconnects a node. Rig can't follow and has to read the dashed lines above.
- **Rooms:**
  1. **The Hand:** constrain the hand to swing Poly across.
  2. **The Spine:** Poly dives to reconnect the spine. Each vertebra rises as a stepping stone above the fluid for Rig.
  3. **Bind Pose:** both hold their marks while the hero snaps into a T-pose, which opens the exit.
- **Story beat:** the hero can now move. They're starting to see why each of them was turned into what they are.

### Level 3: Animation, "The Timeline"
- **World:** a stage built on a giant timeline ruler, with keyframe diamonds as platforms and dotted motion paths. The rigged hero, now huge, plays a walk cycle across the set.
- **New verbs:**
  - Poly **Scrubs**: the playhead is a heavy block on the timeline track. Poly pushes it, and everything animated in the room moves to that frame: platforms, a swinging pendulum, the giant's foot. Onion-skin ghosts show the next frames.
  - Rig **Sets Keys / Plays**: on a key icon, Rig records the current pose of an object. On a play icon, the animation loops in real time, and Rig crosses it with good timing.
- **Graph layer:** the Graph Editor. The pool's floor is made of animation curves, and Poly walks below them to flatten a tangent so a platform eases in slowly enough for Rig.
- **Rooms:**
  1. **Frame by Frame:** Poly scrubs and Rig crosses the paused platforms.
  2. **The Walk Cycle:** ride the giant's feet in a loop, with Rig choosing when to play.
  3. **Ease Out:** Poly fixes the curve underneath and Rig makes the final leap.
- **Story beat:** they argue about timing. Then the hero's walk cycle shows that they work best together.

### Level 4: Lighting, "The Light Rig"
- **World:** a dark soundstage. Only lit surfaces are real: unlit geometry is a wireframe ghost that you fall through. Lights stand on stands with visible cones. The hero is the centrepiece.
- **New verbs:**
  - Rig **Aims Lights**: on a bulb icon, Rig rotates a light to its next angle. Wireframe platforms inside the cone turn solid and shaded.
  - Poly **Casts Shadow**: some surfaces are "shadow catchers" that are solid only while in shadow. Poly stands in the beam, and **Poly's shadow becomes Rig's bridge**. Rig casts no shadow, so only Poly can do this.
- **Graph layer:** the light-linking editor. Poly unplugs a light from an object so it stops lighting a barrier.
- **Rooms:**
  1. **Key Light:** aim to build a path.
  2. **Shadow Bridge:** Poly holds the beam and Rig walks across the shadow.
  3. **Three-Point:** key, fill and rim light must all point at the hero at once, which needs both players and a light-linking dive.
- **Story beat:** the set looks like the film they imagined. The deadline clock on the far wall ticks louder.

### Level 5: Rendering, "The Final Frame"
- **World:** the finished set, fully shaded. The film's **render camera** stands over it with its frustum drawn as lines. Render buckets sweep the floor tile by tile.
- **New verbs:**
  - **Render passes:** a camera icon switches between the **beauty pass** and the **wireframe pass**. Beauty-only geometry is solid for Poly, and wireframe-pass geometry is solid for Rig. Usually the player who isn't moving is the one who switches.
  - **Bucket sweep:** rendered tiles become final and solid, and tiles still waiting are wireframe. Players move with the sweep.
  - **Bind (finale):** Rig climbs into Poly and they **bind into one character**. P1 moves, P2 poses: jumping and reaching arms. Mesh and rig are finally one, the way a finished character is.
- **Rooms:**
  1. **Passes:** switching puzzles.
  2. **The Bucket Run:** keep up with the sweep.
  3. **The Hero Shot:** walk the bound hero to the camera mark inside the frustum and strike the pose. The render bar fills, the final frame becomes a door, and the ending plays: the animators at their desks, the film playing, the credits.
- **Story beat:** to be seen, Rig has to be inside Poly; to move, Poly needs Rig. The finale is the theme turned into a mechanic.

## 5. Progression at a glance

| Level | Poly gains | Rig gains | Graph layer | The level's output |
|---|---|---|---|---|
| 1 Modeling | Extrude, Translate | Draw Curve | none yet (holes = missing faces) | watertight model |
| 2 Rigging | Weights (bends red zones) | Constrain | constraint graph | rigged hero |
| 3 Animation | Scrub the playhead | Set Key / Play | graph editor curves | walk cycle |
| 4 Lighting | Cast Shadow | Aim Lights | light linking | lit set |
| 5 Rendering | (bound with Rig) | Switch passes | render passes | final frame → exit |

Abilities carry forward, so later rooms mix verbs from earlier levels.

## 6. Mapping to the current demo code
The current 3-level greybox already has most of the basic mechanics; they need renaming and re-skinning more than rewriting.

| Now in code | Becomes |
|---|---|
| `Character.Stone` / `Character.Sprout` | Poly / Rig |
| `AbilitySpot` (stone glyph / seed glyph) | Tool icons in each character's colour |
| `PoweredMover` pillar | Extrude |
| `VineGrowth` + `Climbable` | Draw Curve |
| `PushBlock` | Translate (adds the gizmo cue); in level 3 the playhead block |
| `WaterVolume`, `Floater` | Graph fluid and floating nodes |
| Underwater valve (`AbilitySpot` under water) | Node socket in the Graph |
| `PressurePlate (heavy)` | Pose lock |
| `KillZone`, respawn | Missing faces, Revert to autosave |
| `Room` + `CoopCamera` | Viewport framing + autosave |

New systems still to build:

| System | Level | Rough design |
|---|---|---|
| `ConstraintControl` | 2 | While Rig stands in the ring, a target `KinematicMover` copies Rig's displacement (with a scale and limits). |
| `WeightZone` | 2 | A hinged platform that tilts toward Poly's weight (reusing the plate logic for a smooth value instead of on/off). |
| `TimelineTrack` | 3 | Push block position along the track → `t` in [0, 1] → every `Keyframed` object in the room samples its keys at `t`. |
| `PlayToggle` | 3 | Loops `t` over time; onion-skin ghosts are static copies at future keys. |
| `LightCone`, `LitSurface`, `ShadowCatcher` | 4 | A cone check plus a raycast from the light; solid when lit, or solid when the ray hits Poly. |
| `RenderPass` | 5 | A global toggle that enables each layer's colliders and renderers. |
| `BucketSweep` | 5 | Tiles that switch from wireframe to solid on a schedule. |
| `Bind` | 5 | Merges both players into one controller with split input. |

## 7. Suggested build order
1. Rename and re-skin the current demo into Levels 1 and 2 (Modeling, Rigging with the graph layer): mostly art and builder changes.
2. Build `TimelineTrack` for Level 3, then `LightCone` / `ShadowCatcher` for Level 4.
3. Build Level 5 last, since `Bind` is the most complex system. A simpler fallback finale: Poly stands on the camera mark while Rig presses Render.
4. Add tests per mechanic as before, then playtest each level with classmates.

## 8. Open questions for us
- The animators' real names, looks and personalities (do we base them on ourselves?).
- Which software it is: an invented one, so we don't copy any real UI.
- Is there an antagonist (a crash, the deadline, corrupted data), or is the pipeline itself enough?
- Which hero character does their film star? It's on screen in every level.
