# Characters: Polly, Rick and the cat

**English** | [中文](CHARACTERS.zh-CN.md)

## Fixed definitions (decided)

| | **Polly** (P1) | **Rick** (P2) |
|---|---|---|
| Pronouns | she / her | he / him |
| Job at the studio | **Modeler** | **Rigger and animator** |
| Colour | **Blender orange `#E87D0D`** | **Blender blue `#265787`** (rim/glow `#4D8FD6` so he reads against the dark viewport) |
| Inside Blender | A low-poly **mesh**: heavy (presses weight pins), casts a shadow, shows up in renders. Holds the modeling tools (Grab, Scale, Extrude) and Grab in later departments | An **armature**: light, jumps high, casts no shadow, never renders. Holds Rotate (bones, controls, lamps, camera) and Insert Keyframe |

Both colours come from the official Blender logo palette (orange PMS 716 `#E87D0D`, blue PMS 647 `#265787`, see [blender.org/about/logo](https://www.blender.org/about/logo/)). They are used only as character colours; the game never uses the Blender logo itself.

## The cat (star of the commercial)
- **Look:** a small, slim, short-haired **dark grey cat** with **large yellow-amber eyes**, long legs, big expressive ears and a thin tail. Natural, almost wild proportions rather than a cartoon mascot. The mood and the wordless, observant personality take inspiration from the cat in ***Flow*** (Gints Zilbalodis, 2024), a feature film made entirely in Blender, which fits a story set inside Blender.
- **Ours, not theirs:** we model our own cat from real-cat references and our own sketches. We don't copy *Flow*'s model, textures or shots, and no stills from the film are stored in this public repo (see [references](references/README.md) for links only).
- **Behaviour:** curious and silent, communicates with ears, tail and eyes. In Animation and Lighting it's a giant that the players ride and light. In the final frame, it eats from the MEOW-MUNCH bowl.
- **Name:** still open.

## The client: MEOW-MUNCH
A fictional cat food brand. The wordmark is built from thick, round strokes like soft paw pads: the **O is a paw print**, the **hyphen is a toe bean**, and a trail of paw prints walks over "MUNCH". The tagline (placeholder) is *"Every bite a pounce"*. Palette: plum ink `#3B2A4D`, coral pad `#FF8A6B`, soft bean `#FFB59E`, cream `#FFF4E6`.

![MEOW-MUNCH logo](art/meow-munch-logo.png)

Source: [`art/meow-munch-logo.svg`](art/meow-munch-logo.svg). The product (a MEOW-MUNCH can) appears as a blockout prop in Modeling and as the hero prop in the final frame.

## Three versions of Polly and Rick: pick one

![Character concepts](art/character-concepts.png)

*Silhouette study for proportion, colour and costume, not final art. Regenerate it with `python3 docs/art/make_concepts.py`.*

### Version A: "The Studio Pair" (same age, colleagues, grounded)
- **Polly, 27, senior modeler:** average height, a faceted dark bob, round glasses, an oversized orange cardigan, headphones round her neck. She keeps a sticky-note checklist on everything.
  - **Personality:** quiet, precise, dry sense of humour. Under pressure she slows down and double-checks.
  - **Inside Blender:** a neat low-poly mannequin. The bob becomes a faceted hair block and the glasses two flat rings.
- **Rick, 26, rigger/animator:** tall and lanky, curly hair, a navy-blue hoodie, an energy-drink can always in hand.
  - **Personality:** talkative, impulsive; he acts out animations with his own body. Under pressure he speeds up and improvises.
  - **Inside Blender:** a long-limbed armature with the hood drawn as a curve.
- **Their arc:** two equals who annoy each other's working style and learn to trust it.
- **Gameplay feel:** close to the current demo. The contrast is mostly in movement (careful vs. quick), less in size.

### Version B: "Mentor and Rookie" (recommended)
- **Polly, 38, lead modeler:** tall and sturdy, hair in a bun with a pencil stuck through it, an orange utility vest with tool pockets, sleeves rolled up. She's the one who loves cats, and she pitched this commercial.
  - **Personality:** calm, patient, a natural teacher, quietly stubborn. Under pressure she gets steadier.
  - **Inside Blender:** a big, blocky, heavy mesh with the bun as a faceted sphere.
- **Rick, 22, junior animator (rigging too):** small and bouncy, a blue pom-pom beanie, an oversized blue jacket, sneakers.
  - **Personality:** eager, overconfident, wants to prove himself, talks with his hands. Under pressure he panics, then improvises something brilliant.
  - **Inside Blender:** a small, springy armature with squash-and-stretch bones; the pom-pom is a control sphere.
- **Their arc:** he learns patience, and she learns to trust improvisation. The deadline story lands hardest here, because it's his first big job and her studio's reputation.
- **Gameplay feel:** the **size contrast matches the mechanics** best: big, heavy Polly versus small, light, high-jumping Rick, like the different body sizes in *River Tails*. Their silhouettes are easy to tell apart from a high camera.

### Version C: "Toy-Box Stylised" (chunky cartoon)
- **Polly, 24, modeler:** short and round, an orange beanie with two little cat-ear points, orange overalls, big headphones.
  - **Personality:** cheerful, a chatterbox and a perfectionist, obsessed with cats (she gets distracted by the cat in every level).
  - **Inside Blender:** a rounded, geodesic low-poly body, almost a ball with limbs.
- **Rick, 25, rigger/animator:** very tall with noodle limbs, a long fringe over his eyes, a blue track jacket, a headset mic.
  - **Personality:** shy and quiet, expresses himself through gestures and animation, which suits a game without dialogue.
  - **Inside Blender:** long, stretchy IK chains.
- **Their arc:** the loud one learns to listen, and the quiet one learns to lead.
- **Gameplay feel:** the strongest **shape contrast** (round vs. linear). Very readable and toy-like, but a step away from the "real studio" grounding of the story.

### Comparison

| | A Studio Pair | B Mentor and Rookie | C Toy-Box |
|---|---|---|---|
| Silhouette contrast from a high camera | medium | **high (size)** | **high (shape)** |
| Fits heavy-Polly / light-Rick mechanics | good | **best** | good |
| Story arc strength | medium | **strong** | medium |
| Modeling and rigging cost for us | low | medium | medium |
| Tone | grounded | warm, grounded | cartoon |

**My recommendation is B**, because the mechanics, the silhouettes and the story all point the same way. A is the cheapest to make. C is the most playful.

## Expression without dialogue
Whatever version you pick, the game has no spoken lines. Characters express themselves with:
- **emote buttons** (wave, point, cheer), drawn as Blender-style viewport gestures;
- small Blender-style info reports for story beats;
- a human-form "flashback" of each animator at their desk in the opening and the ending.
