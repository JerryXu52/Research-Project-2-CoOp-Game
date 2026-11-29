# Level Design: the final game

**English** | [中文](LEVEL_DESIGN.zh-CN.md)

Status: v1 draft (2026-11-29). This is the authoritative room-by-room plan for the official version and replaces the level sketches in [GAME_DESIGN.md](GAME_DESIGN.md) section 4. The current demo (v0.8.0) is a frozen greybox and is not changed further.

## 0. Design rules for every room

1. **Every interaction is a real Blender operation that belongs to that stage of the pipeline.** If a modeler, rigger, animator or lighter wouldn't do it at that stage, it doesn't go in that level. The room teaches what the stage *is*.
2. **Every puzzle moves the commercial forward.** Solving a room visibly finishes part of the cat, the set or the shot, so the story is told by the level itself. A camera pull-back at the end of each room shows what the players just made.
3. **Polly does what a modeler does, and Rick does what a rigger/animator does.** Their abilities are their jobs. When they need each other, it's because the pipeline needs both crafts.
4. **No text prompts.** Hints are Blender's own visual language: tool icons, gizmos, wireframe, weight colours, keyframe diamonds, node noodles and light cones.
5. **The deadline is pressure, not punishment.** Puzzle rooms are untimed. The last room of each level is a deadline run with a purge wall, and being caught only reverts you to that room's autosave.

### Structure and the clock
Each level has **four rooms**:

| Room | Purpose |
|---|---|
| 1 | Introduces the new verb safely |
| 2 | Makes the two players depend on each other |
| 3 | A twist, usually including the node layer |
| 4 | The **deadline run**, ending in a story moment |

The status-bar clock advances when rooms and levels are finished. It does not tick while players are solving.

| Part | Workspace tab | Clock at start → end | What gets finished |
|---|---|---|---|
| Prologue | (the studio) | 23:41 → 23:47 | the crash |
| Level 1 | Modeling | 23:47 → 01:30 | the cat's mesh, and the MEOW-MUNCH can |
| Level 2 | Rigging | 01:30 → 03:15 | the rigged cat |
| Level 3 | Animation | 03:15 → 05:00 | the walk cycle to the bowl |
| Level 4 | Lighting | 05:00 → 07:00 | the lit kitchen set |
| Level 5 | Rendering | 07:00 → 08:59 | the final frame, delivered at 08:59 |
| Epilogue | (the studio) | 08:59 → 09:00 | the email goes out |

Target length is about **60–90 minutes** for a first co-op playthrough: 20 puzzle rooms, plus the prologue and epilogue.

### Art direction across the game: from grey to colour
The game's look follows the shot from viewport to final render. **Level 1 is almost all grey.** Each level adds one layer of what a finished image needs:

| Level | Adds |
|---|---|
| Modeling | form |
| Rigging | structure |
| Animation | motion and time |
| Lighting | light and shadow |
| Rendering | full colour, texture and atmosphere |

The music works the same way: each level adds one instrument to a single theme, and the full arrangement plays only in the finale. Polly orange and Rick blue stay constant throughout.

### Collectibles (optional, story-only)
One **client sticky note** is hidden in each level, in MEOW-MUNCH colours. Each shows a piece of client feedback ("Can the cat be cuter?", "Bigger logo!", "Love the eyes!"), and together they tell the backstory of the commercial. They don't affect progress.

---

## Prologue: "Ctrl+S" (the studio, playable)
**Story:** 23:41 in a small studio. Polly and Rick walk around in human form, with no powers. The office cat (an optional idea below) is asleep on a warm monitor. On the wall: the MEOW-MUNCH storyboard and a big clock reading the deadline, *09:00*.

**Play:** walk-only tutorial for moving and jumping. Polly sits at the modeling desk and Rick at the animation desk, and each presses Act at their own computer. Polly merges the two scenes, the progress bar freezes, the screen goes white, and both are pulled in.

**Style:** warm, dim, real-world colour: desk lamps, the blue glow of monitors, empty energy-drink cans, cables, plants. It's the only "normal" colour until Level 5, so the contrast is felt.

**Optional story idea (no villain):** the studio's own sleepy grey cat walked across the keyboard and caused the freeze. It's also the real-life reference for the commercial's cat, and its paw prints appear on the keyboard in the epilogue.

---

## Level 1: Modeling, "The Blockout"
**Story:** they wake up in Blender's startup file. The commercial's cat exists only as a rough set of primitives. As modeler, Polly is in her element, and Rick discovers he's now just bones and curves. By the end they have finished the cat's mesh and seen the clock.

**What the level teaches:** Polly can **Extrude** faces and **Move** blocks. Rick can **Draw Curve** and climb high. Both can climb curves.

### Style concept
- **Look:** Blender's *Solid* shading, close to a clay matcap. Everything is light grey (`#BDBDBD`) with a thin dark wireframe overlay on its edges. There's the endless grid with red and green axes, and orange vertex dots and outlines wherever something is selectable.
- **Light:** flat, shadowless studio lighting, like a viewport with no lights: calm, even, a blank page.
- **Shapes:** pure primitives (cubes, cylinders, cones, spheres), oversized and arranged like an unfinished sculpture.
- **Audio:** a soft solo piano motif plus quiet "click" sounds when vertices snap.
- **Postcard moment:** the camera pulls back and the floating cubes and cylinders turn out to be a cat in blockout, with the players standing on its back.

### 1-1 "Startup File"
- **Room:** the classic startup scene: a grey cube, a camera and a light on the grid.
- **Puzzle:** a gap in the grid floor ("missing faces") blocks the way. Rick can jump the cube; Polly can't. Polly **moves** the cube (move gizmo arrows) into the gap, and it becomes a bridge.
- **Why it fits:** every Blender session starts with this cube. Using it, rather than deleting it, is the first act of making something.
- **Cues:** the move gizmo appears on the cube when Polly is near. The missing faces show black backfaces.

### 1-2 "Extrude the Legs"
- **Room:** four square face-plates in the floor arranged like paw positions, with a high ledge behind them.
- **Puzzle:** Rick stands on a plate, and Polly **extrudes** it to lift him to the ledge. Rick then draws a curve down for Polly. All four plates must end up raised to open the way. Because each plate needs someone standing on it to be useful, the players alternate.
- **Why it fits:** the four extruded pillars are the **cat's four legs** being blocked out. The pull-back shows legs under the cat's body.
- **Cues:** orange extrude icons on the plates, with the cat's silhouette faint in the floor grid.

### 1-3 "Mirror Modifier"
- **Room:** perfectly symmetrical across the red X axis, which runs through the middle. A wall divides the two halves, with Polly on the left and Rick on the right.
- **Puzzle:** anything Polly extrudes on her side is **mirrored** onto Rick's side. Rick needs a staircase on his side, but there are no plates there. Polly extrudes on the left so the mirror builds Rick's stairs. Rick then draws a curve over the wall that brings Polly across.
- **Why it fits:** modelers build half a character and mirror it. This is how the cat's face gets made symmetrical.
- **Cues:** a translucent mirror plane along the X axis, and "ghost" previews on the mirrored side.

### 1-4 Deadline run: "Merge by Distance"
- **Room:** the cat's head. It's a long run across the open mesh of the head, full of holes, with the purge wall advancing from behind as the clock nears 01:30.
- **Puzzle (in motion):** Polly pushes face-blocks into holes to **fill faces** for Rick. Rick races ahead and draws curves up to the ear tips. The exit is two loose vertices at the tip of the cat's ear. When both players stand on them, the vertices **merge**, the mesh closes and the cat has its ears.
- **Bonus prop:** on the way out, the MEOW-MUNCH can, a simple cylinder, sits waiting to be "modeled". It appears finished in Level 5.
- **Story beat:** the info report reads `Mesh is manifold`. The cat's blockout is whole. The clock reads 01:30, and they realise there are still four stages to go.

---

## Level 2: Rigging, "The Bone Field"
**Story:** inside the cat's body. The mesh is finished but can't move. Rick is the expert here and finally leads, while Polly learns her weight matters. By the end the cat is bound to its armature and stands up.

**New verbs:** Rick **Constrain**: he steps into a control circle and the linked bone copies his movement. Polly **Weight**: on red weight-paint areas, her weight bends the bone. **Node layer introduced:** constraint graph pools.

### Style concept
- **Look:** Blender's **X-ray** view. The cat's mesh is a huge translucent grey shell, and the armature inside glows in pose-mode blue.
  - Floors show the **weight-paint gradient**: blue (0) → green → yellow → red (1).
  - Control shapes are bold blue circles.
  - Node pools use the constraint editor's teal and purple.
- **Light:** cool and dim, with a soft blue rim light from the bones, like a museum of skeletons at night.
- **Shapes:** octahedral bones as bridges, ribs as arches, the spine as a winding road.
- **Audio:** plucked strings join the piano, with wooden "click" sounds as joints rotate.
- **Postcard moment:** the full skeleton glowing inside the transparent cat, with two tiny figures on its spine.

### 2-1 "The Paw"
- **Room:** the cat's front leg as a big bone that can swing, with a gap beyond it.
- **Puzzle:** Rick steps into the paw's control circle and walks in an arc; the leg bone **copies** his movement and swings across the gap. Polly rides the bone. Then Polly holds a "pose lock" plate (heavy) so the bone stays put while Rick crosses.
- **Why it fits:** a rigger's first job is to connect controls to bones so animators can pose them.

### 2-2 "Weight Paint"
- **Room:** the cat's tail lying across a chasm. Its base is red (full weight) and its tip blue.
- **Puzzle:** the tail acts as a lever. Polly standing on the **red** section bends it down, which raises the tip so Rick can jump up to a high ledge. The blue section doesn't respond to her. Rick then uses the ear-tip control (a control circle) to swing a whisker curve down for Polly.
- **Why it fits:** weight painting decides how much each part of the skin follows a bone. Here the players can feel it.
- **Cues:** the weight colours themselves. Red areas visibly sag under Polly.

### 2-3 "IK Spine" (node layer)
- **Room:** the spine runs over a teal constraint-graph pool. The vertebrae are disconnected and lie scattered underneath.
- **Puzzle:**
  1. Polly sinks into the pool and walks among the constraint nodes. She plugs the "IK" node into the spine chain, and the dashed link lights up.
  2. Above, Rick moves the IK target (a control circle). The whole spine bends along with it, and the vertebrae rise out of the fluid as stepping stones.
  3. Rick crosses on the vertebrae, then holds the target still so Polly can climb out on them.
- **Why it fits:** inverse kinematics lets one control pose a whole chain. It's how animators get a natural curve in a cat's back.

### 2-4 Deadline run: "Bind to Armature"
- **Room:** the cat lies on its side. Four paws carry pose-lock plates, and the root bone is at the far end. The purge wall advances along the floor.
- **Puzzle (in motion):** Polly holds the paw plates one by one, so the skin locks to the bones. Meanwhile Rick sprints to the root bone and **binds** the mesh to the armature (`Ctrl+P`).
- **Story beat:** the cat **stands up**, lifting both players high above the purge wall. They run along its back to the exit. Info report: `Armature bound to Cat_body`.

---

## Level 3: Animation, "The Timeline"
**Story:** the rigged cat now has to walk to its MEOW-MUNCH bowl. Rick wants to rush the motion, while Polly wants every pose right. They argue, and the room proves both right: good animation needs strong poses *and* timing.

**New verbs:**
- Polly **Scrubs**: she pushes the heavy playhead block along the timeline, and everything animated jumps to that frame.
- Rick **Inserts Keys** and presses **Play**: he records a pose, and in real time the animation loops.
- **Node layer:** Graph Editor curve pools.

### Style concept
- **Look:**
  - The floor is Blender's **Timeline / Dope Sheet**: frame numbers every 10 frames, a blue playhead line across the room.
  - Keyframes are white diamonds, and selected ones glow orange.
  - **Motion paths** are dotted arcs. **Onion-skin ghosts** in warm (past) and cool (future) translucent colours show where things go.
- **Light:** the first hint of warmth. A pale dawn gradient starts on the viewport background, because time is literally passing.
- **Shapes:** arcs and rhythms, repeated elements spaced like frames.
- **Audio:** a light percussion beat locked to 24 frames per second. Scrubbing makes a tape-scrub sound, and Play starts the groove.
- **Postcard moment:** the giant cat mid-stride over the timeline, with onion-skin copies of it fanning out behind.

### 3-1 "Frame by Frame"
- **Room:** a field of paw-print platforms (the cat's walk) that sit at different heights depending on the frame.
- **Puzzle:** Polly pushes the playhead block along the track. At frame 1 one path is complete, and at frame 12 another. Rick crosses part of the route each time Polly finds the right frame. Then Rick holds the playhead with a pose-lock while Polly crosses.
- **Why it fits:** animators check a walk frame by frame. Here the poses *are* the platforms.

### 3-2 "Insert Keyframe"
- **Room:** a single big cushion that the cat jumps onto in the commercial, and a high shelf.
- **Puzzle:**
  1. Rick stands next to the cushion and **inserts a key**: frame 1, cushion on the floor.
  2. Polly **moves** the cushion up onto a block, and Rick inserts a second key: frame 24, cushion high.
  3. Polly scrubs, and the cushion now **interpolates** between their two keys. It's a moving platform the players made themselves, which they ride to the shelf.
- **Why it fits:** the animator sets the keys and the computer fills in the in-betweens. The players feel what "in-between" means.
- **Cues:** keyframe diamonds pop onto the timeline floor when keys are inserted, and a motion path appears between the two poses.

### 3-3 "Graph Editor" (node layer)
- **Room:** a platform that crosses a gap far too fast and overshoots, flinging Rick off. Under the room is a pool whose floor is a big **F-curve** with handle pads.
- **Puzzle:**
  1. Polly sinks into the Graph Editor pool and stands on a curve handle; her weight **flattens** it into an ease-in/ease-out.
  2. Above, the platform now starts and stops gently, and Rick rides it across.
  3. Rick presses a key icon to lock the fixed curve, which keeps it working without Polly, then draws a curve so Polly can climb out.
- **Why it fits:** polishing curves is what turns mechanical motion into believable motion.

### 3-4 Deadline run: "Walk Cycle"
- **Room:** the giant cat walks in a loop (a Cycles modifier) across a long timeline stage toward the bowl. Its paws lift and land in rhythm.
- **Puzzle (in motion):** Rick presses **Play**. Both ride the cat's paws, which rise and fall, jumping between them on the beat to reach its back. Polly scrubs a "speed" playhead block to slow the cycle in one hard section. The purge wall follows the cat's tail.
- **Story beat:** the cat reaches its bowl and sniffs it. Info report: `Walk cycle baked`. Polly and Rick, who argued at the start, high-five on the cat's head (emote).

---

## Level 4: Lighting, "The Light Rig"
**Story:** the scene is animated but completely dark. Only what is lit will exist in the commercial. The clock turns red, and the tension peaks before the final push.

**New verbs:**
- Rick **Aims Lights**: he rotates a light to its next angle. Wireframe geometry in the cone turns solid.
- Polly **Casts Shadow**: shadow-catcher surfaces are solid only while in shadow. Her shadow becomes Rick's bridge, and Rick has no shadow.
- **Node layer:** Shader Editor and light-linking pools.

### Style concept
- **Look:** a black stage. Unlit geometry is faint grey wireframe, and lit geometry suddenly appears shaded and coloured.
  - **Volumetric light cones** in three colour temperatures: a warm amber key (~3200 K, `#FFB46B`), a cool blue fill (`#8FB8FF`) and a white rim.
  - The kitchen set (counter, window, chair, the bowl) is revealed piece by piece.
- **Light:** high contrast and theatrical, like a soundstage before the shoot.
- **Shapes:** soft cones and long shadows. Polly's silhouette is the hero shape of the level.
- **Audio:** sparse piano and low strings. Each light switching on plays a warm swell. As the clock turns red, a soft heartbeat-like pulse appears.
- **Postcard moment:** Rick walking across a bridge made of Polly's long shadow over the dark void.

### 4-1 "Key Light"
- **Room:** a dark void crossed by wireframe ghost platforms, with a big spot light on a stand.
- **Puzzle:** Rick aims the key light in steps, and each angle makes a different set of platforms solid. Rick lights a path for Polly, then Polly holds a pose-lock to keep the light still while Rick aims a second light for himself.
- **Why it fits:** in lighting, the shot only contains what the light reveals.

### 4-2 "Shadow Catcher"
- **Room:** a light shining across a gap. The far side's floor is a "shadow catcher" that only exists in shadow.
- **Puzzle:** Polly stands in the beam. Her **shadow** falls across the gap and becomes solid, and Rick walks across on it. Polly moves left and right to steer the bridge while Rick climbs. Then Rick aims the light so Polly's shadow lands on a raised catcher she can climb.
- **Why it fits:** Blender's *Shadow Catcher* is a real lighting and compositing tool. Here it says something about the characters too: Rick is weightless and invisible, and Polly gives him something to stand on.

### 4-3 "Light Linking and the Cat's Eyes" (node layer)
- **Room:** a barrier lit by a stray light makes a solid wall, and the exit corridor is pitch dark. The cat sits nearby, dull and unlit.
- **Puzzle:**
  1. Polly dives into the Shader Editor pool and **unlinks** the stray light from the barrier. The barrier goes dark and becomes passable wireframe.
  2. Polly then plugs an **Emission** node into the cat's eye material. The cat's yellow eyes glow and light the dark corridor, making its platforms solid.
  3. Rick crosses first and aims a light back to bring Polly out.
- **Why it fits:** light linking and emission shaders are real lighting tools. Giving the cat glowing eyes is also the commercial's signature shot, and it nods to the cat that inspired it.

### 4-4 Deadline run: "Three-Point Lighting"
- **Room:** the kitchen set around the cat, with three lights (key, fill, rim) on separate platforms. The purge wall closes in and the clock flashes red.
- **Puzzle (in motion):**
  - Each light, once aimed at the cat, reveals one section of the escape route.
  - Rick aims the key and rim lights. Polly holds the fill light's pose-lock and casts a shadow bridge for Rick's last jump.
  - Once all three hit the cat, the **whole set lights up** in colour for the first time.
- **Story beat:** Polly and Rick see the commercial they pitched. Info report: `Lighting approved`. The clock reads 07:00, with two hours to render.

---

## Level 5: Rendering, "The Final Frame"
**Story:** the last stage. The render camera is fixed and the commercial's final frame must render before 09:00. At the end Polly and Rick **bind into one character**: the mesh needs the rig to pose, the rig needs the mesh to be seen.

**New verbs:**
- **Render passes:** a camera icon switches between the **Combined** and **Wireframe** passes. Combined-only geometry is solid for Polly, and Wireframe geometry is solid for Rick.
- **Samples:** noise.
- **Tiles:** a sweep.
- **Bind:** the finale.
- **Node layer:** Compositor pools.

### Style concept
- **Look:** **full colour for the first time**: the finished commercial.
  - A cosy kitchen at morning, sunlight through the window, a wooden floor, a soft rug, plants.
  - The MEOW-MUNCH can and bowl in coral `#FF8A6B`, plum `#3B2A4D` and cream `#FFF4E6`.
  - The render camera's **frustum** is drawn as glowing white lines.
  - Areas not yet rendered show **render noise** (grainy speckle) that clears as samples rise.
- **Light:** warm golden morning light. It's the result of everything from Level 4.
- **Shapes:** soft, rounded and lived-in, like a real commercial set, in contrast with the primitives of Level 1.
- **Audio:** the full theme with every instrument from all five levels. The render bar's progress drives the music's build.
- **Postcard moment:** the bound Polly-and-Rick character in a final pose beside the cat eating from its MEOW-MUNCH bowl, framed exactly by the render camera.

### 5-1 "Render Passes"
- **Room:** a dining table and shelves. Some platforms exist only in the Combined pass and others only in the Wireframe pass.
- **Puzzle:** whoever is standing still switches passes for the other player at the camera icon. Rick crosses wireframe-only shelves (he *is* wireframe) while Polly is on a Combined-only path, and the two routes cross several times.
- **Why it fits:** renders are split into passes. Rick being "wireframe" and Polly being "shaded" are literally different passes.

### 5-2 "Samples and Denoise" (node layer)
- **Room:** the floor under the window is still **noisy**. Grainy tiles flicker in and out, so you can't trust them.
- **Puzzle:**
  1. Polly stands on "sample" plates. Her weight holds the render longer, the noise settles and the tiles become solid for Rick.
  2. Rick reaches a Compositor pool switch, but only Polly can sink, so she dives and plugs in a **Denoise** node. The whole floor clears permanently.
- **Why it fits:** sampling and denoising are the real fight against time in rendering. More samples mean a cleaner image but a slower one.

### 5-3 Deadline run: "Tile Run"
- **Room:** a long kitchen counter. Render tiles finish in order down its length: finished tiles are solid colour, and tiles ahead are still wireframe. The purge wall follows the last finished tile.
- **Puzzle (in motion):** move with the tile sweep. Polly holds pass switches as the tiles flip, and Rick sprints across tiles just as they finish. One section needs a shadow bridge (Level 4) and one an extrude (Level 1), recapping the whole pipeline.

### 5-4 Finale: "The Hero Shot"
- **Room:** the camera's frustum frames the bowl. The cat waits, and a camera mark (an X of tape on the floor) sits beside the bowl.
- **Bind:** Rick climbs into Polly, and the **armature parents into the mesh**. One character now: **P1 moves and P2 poses** (jumping, reaching arms).
- **Puzzle (gentle, celebratory):** the bound character walks the final route, where P1 needs P2's jump and P2 needs P1's weight. Then it steps onto the mark and both press Act together to **strike the pose**.
- **Story beat:**
  1. The render bar and the deadline clock race. At 08:59:58 the last tile completes.
  2. The final frame (the cat eating, the MEOW-MUNCH can, Polly and Rick bound together in the corner of the shot) **becomes a door**.
  3. Info report: `Saved: MEOW-MUNCH_final_v12_FINAL.blend`.

---

## Epilogue: "09:00"
Polly and Rick wake at their desks with the morning sun coming in. The commercial plays on the monitor, and the email to the client goes out at 08:59. The credits roll over the commercial and the collected sticky notes. If the optional story idea is used, the real studio cat walks across the keyboard one more time, leaving paw prints on the screen.

---

## Mechanics and systems summary

| Mechanic | Level | Polly / Rick | Blender meaning | Status |
|---|---|---|---|---|
| Move block | 1 | Polly | Move (`G`) | demo has it (`PushBlock`) |
| Extrude face | 1 | Polly | Extrude (`E`) | demo has it (`PoweredMover` pillar) |
| Draw curve / climb | 1 | Rick (both climb) | Bézier curve | demo has it (`VineGrowth`, `Climbable`) |
| Missing faces | 1 | both | non-manifold holes | demo has it (`KillZone`) |
| Mirror modifier | 1 | Polly → mirrored | Mirror modifier | **new**: `MirrorLink` duplicates extrudes |
| Merge vertices exit | 1 | both | Merge by Distance | **new**: two-player goal |
| Constrain (control circle) | 2 | Rick | Child Of constraint | **new**: `ConstraintControl` |
| Weight lever | 2 | Polly | Weight Paint | **new**: `WeightZone` (hinged) |
| IK chain | 2 | both | IK constraint | **new**: chain of `KinematicMover`s |
| Pose lock (heavy plate) | 2+ | Polly | pose / lock | demo has it (`PressurePlate heavy`) |
| Node pools (sink / revert) | 2+ | Polly sinks, Rick reverts | node editors | demo has it (`WaterVolume`) |
| Socket switches in pools | 2+ | Polly | node links | demo has it (`AbilitySpot` underwater) |
| Scrub playhead | 3 | Polly | Timeline scrub | **new**: `TimelineTrack` + `Keyframed` |
| Insert key / Play | 3 | Rick | `I` key / Play | **new**: `KeyRecorder`, `PlayToggle` |
| F-curve handle | 3 | Polly | Graph Editor | **new**: easing parameter on movers |
| Walk-cycle ride | 3 | both | Cycles modifier | **new**: animated giant cat |
| Aim light / lit surfaces | 4 | Rick | lights | **new**: `LightCone`, `LitSurface` |
| Shadow catcher | 4 | Polly | Shadow Catcher | **new**: `ShadowCatcher` |
| Light linking / emission | 4 | Polly | Light Linking, Emission | **new** (reuses socket switches) |
| Render passes | 5 | either | View layers / passes | **new**: `RenderPass` |
| Samples / denoise | 5 | Polly | Samples, Denoise node | **new**: flickering tiles |
| Tile sweep | 5 | both | render tiles | **new**: `TileSweep` |
| Bind | 5 | both | Parent to armature | **new**: `Bind` controller |
| Deadline run / purge wall | all | both | Purge unused data | **new**: `DeadlineClock`, `PurgeWall` |

## Scope plan for the Dec 15 showcase
The full game is about 20 rooms. With the class milestones (Dec 1 core co-op, Dec 8 levels, Dec 14 polish), we propose three tiers:

| Tier | Contents | Realistic by |
|---|---|---|
| **A: vertical slice (minimum)** | Prologue, all of Level 1 (4 rooms) and the Level 5 finale only ("The Hero Shot" with a simple Bind) | Dec 14 |
| B: showcase | Tier A + Level 2 (rigging) + the deadline-run system | Dec 14 if Level 1 is done by Dec 5 |
| C: full game | All five levels and the epilogue | after the course |

We recommend building **Tier A first**. It shows the whole story arc (crash → first stage → final render), and Level 1 mostly reuses systems already in the demo.

## Open items
- Character look (version A, B or C in [CHARACTERS.md](CHARACTERS.md)). Rooms assume Polly is larger and heavier than Rick, which fits all three versions.
- The cat's name, and whether to use the optional "studio cat caused the crash" idea.
- Whether Bind in the finale needs split controls (P1 move, P2 pose) or a simpler shared control.
