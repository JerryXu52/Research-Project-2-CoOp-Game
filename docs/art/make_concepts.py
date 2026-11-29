"""Generates docs/art/character-concepts.svg: three look options for Polly and Rick.

Each column shows the human animator (left: Polly, right: Rick) and, below, the form each
takes inside Blender (Polly = low-poly mesh, Rick = armature). Shapes are deliberately
simple silhouettes: the point is proportion, colour and costume, not finished art.
Run: python3 docs/art/make_concepts.py
"""
from pathlib import Path

ORANGE = "#E87D0D"   # Blender brand orange (Polly)
BLUE = "#265787"     # Blender brand blue (Rick)
BLUE_LIGHT = "#4D8FD6"  # readable rim/glow for Rick on dark backgrounds
SKIN = ["#F2C9A5", "#C98E64", "#8D5A3B"]
INK = "#1D1D1D"
PANEL = "#303030"
BG = "#232323"
TEXT = "#E6E6E6"
MUTED = "#9A9A9A"

W, H = 1500, 1000
COL = W // 3


def rect(x, y, w, h, fill, rx=0, extra=""):
    return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{rx}" fill="{fill}" {extra}/>'


def circle(cx, cy, r, fill, extra=""):
    return f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="{fill}" {extra}/>'


def poly(points, fill, extra=""):
    pts = " ".join(f"{x},{y}" for x, y in points)
    return f'<polygon points="{pts}" fill="{fill}" {extra}/>'


def text(x, y, s, size=16, fill=TEXT, anchor="middle", weight="400"):
    return (f'<text x="{x}" y="{y}" font-family="Inter,Helvetica,Arial,sans-serif" font-size="{size}" '
            f'font-weight="{weight}" fill="{fill}" text-anchor="{anchor}">{s}</text>')


def human(cx, base, height, body_w, skin, outfit, hair, accessories):
    """A simple standing silhouette. base = y of the feet."""
    head_r = height * 0.11
    head_y = base - height + head_r
    torso_top = head_y + head_r + 4
    torso_h = height * 0.38
    leg_h = base - (torso_top + torso_h)
    out = []
    # legs
    out.append(rect(cx - body_w * 0.32, torso_top + torso_h - 4, body_w * 0.26, leg_h + 4, "#3A3A3A", 6))
    out.append(rect(cx + body_w * 0.06, torso_top + torso_h - 4, body_w * 0.26, leg_h + 4, "#3A3A3A", 6))
    # shoes
    out.append(rect(cx - body_w * 0.36, base - 10, body_w * 0.32, 12, "#EEEEEE", 5))
    out.append(rect(cx + body_w * 0.04, base - 10, body_w * 0.32, 12, "#EEEEEE", 5))
    # torso / outfit
    out.append(rect(cx - body_w / 2, torso_top, body_w, torso_h, outfit, 14))
    # arms
    out.append(rect(cx - body_w / 2 - 14, torso_top + 6, 16, torso_h * 0.9, outfit, 8))
    out.append(rect(cx + body_w / 2 - 2, torso_top + 6, 16, torso_h * 0.9, outfit, 8))
    out.append(circle(cx - body_w / 2 - 6, torso_top + torso_h * 0.95, 8, skin))
    out.append(circle(cx + body_w / 2 + 6, torso_top + torso_h * 0.95, 8, skin))
    # neck + head
    out.append(rect(cx - 6, head_y + head_r - 4, 12, 12, skin))
    out.append(circle(cx, head_y, head_r, skin))
    out.append(hair(cx, head_y, head_r))
    for acc in accessories:
        out.append(acc(cx, head_y, head_r, torso_top, torso_h, body_w))
    return "\n".join(out)


def mesh_form(cx, base, scale, extra_top=""):
    """Polly inside Blender: faceted low-poly figure with orange selection outline."""
    s = scale
    o = f'stroke="{ORANGE}" stroke-width="3" stroke-linejoin="round"'
    e = 'stroke="#555" stroke-width="1.2"'
    out = [
        poly([(cx - 26 * s, base), (cx - 16 * s, base - 52 * s), (cx - 2 * s, base - 52 * s), (cx - 6 * s, base)], "#B8B8B8", o),
        poly([(cx + 6 * s, base), (cx + 2 * s, base - 52 * s), (cx + 16 * s, base - 52 * s), (cx + 26 * s, base)], "#AFAFAF", o),
        poly([(cx - 30 * s, base - 50 * s), (cx - 34 * s, base - 110 * s), (cx, base - 122 * s), (cx + 34 * s, base - 110 * s), (cx + 30 * s, base - 50 * s)], "#C4C4C4", o),
        f'<line x1="{cx}" y1="{base - 122 * s}" x2="{cx}" y2="{base - 50 * s}" {e}/>',
        f'<line x1="{cx - 32 * s}" y1="{base - 80 * s}" x2="{cx + 32 * s}" y2="{base - 80 * s}" {e}/>',
        poly([(cx - 24 * s, base - 128 * s), (cx - 20 * s, base - 168 * s), (cx + 20 * s, base - 168 * s), (cx + 24 * s, base - 128 * s), (cx, base - 122 * s)], "#CFCFCF", o),
        circle(cx, base + 2, 4, ORANGE),  # origin dot
    ]
    if extra_top:
        out.append(extra_top)
    return "\n".join(out)


def bone(x1, y1, x2, y2, width, fill):
    import math
    dx, dy = x2 - x1, y2 - y1
    L = math.hypot(dx, dy) or 1
    nx, ny = -dy / L, dx / L
    mx, my = x1 + dx * 0.2, y1 + dy * 0.2
    pts = [(x1, y1), (mx + nx * width, my + ny * width), (x2, y2), (mx - nx * width, my - ny * width)]
    return (poly(pts, fill, f'stroke="{BLUE_LIGHT}" stroke-width="1.5"')
            + circle(x1, y1, width * 0.55, BLUE_LIGHT) + circle(x2, y2, width * 0.45, BLUE_LIGHT))


def armature_form(cx, base, scale, lanky=1.0, extra=""):
    """Rick inside Blender: octahedral bones and control circles in Blender blue."""
    s = scale
    hip = base - 60 * s * lanky
    chest = hip - 55 * s * lanky
    head = chest - 34 * s
    out = [
        bone(cx, hip, cx, chest, 9 * s, BLUE),
        bone(cx, chest, cx, head, 7 * s, BLUE),
        bone(cx, hip, cx - 16 * s, base, 6 * s, BLUE),
        bone(cx, hip, cx + 16 * s, base, 6 * s, BLUE),
        bone(cx, chest + 6 * s, cx - 34 * s * lanky, chest + 46 * s, 5 * s, BLUE),
        bone(cx, chest + 6 * s, cx + 34 * s * lanky, chest + 46 * s, 5 * s, BLUE),
        f'<ellipse cx="{cx}" cy="{hip}" rx="{30 * s}" ry="{9 * s}" fill="none" stroke="{BLUE_LIGHT}" stroke-width="2.5"/>',
        f'<circle cx="{cx - 34 * s * lanky}" cy="{chest + 46 * s}" r="{9 * s}" fill="none" stroke="{BLUE_LIGHT}" stroke-width="2"/>',
        f'<circle cx="{cx + 34 * s * lanky}" cy="{chest + 46 * s}" r="{9 * s}" fill="none" stroke="{BLUE_LIGHT}" stroke-width="2"/>',
    ]
    if extra:
        out.append(extra.format(cx=cx, head=head, s=s))
    return "\n".join(out)


# ---- hair and accessory pieces ------------------------------------------------------------
def bob(color):
    return lambda cx, hy, r: (f'<path d="M{cx - r * 1.15} {hy + r * 0.7} L{cx - r * 1.2} {hy - r * 0.4} '
                              f'L{cx - r * 0.5} {hy - r * 1.2} L{cx + r * 0.6} {hy - r * 1.2} L{cx + r * 1.2} {hy - r * 0.4} '
                              f'L{cx + r * 1.15} {hy + r * 0.7} L{cx + r * 0.8} {hy + r * 0.7} L{cx + r * 0.7} {hy - r * 0.3} '
                              f'L{cx - r * 0.7} {hy - r * 0.3} L{cx - r * 0.8} {hy + r * 0.7} Z" fill="{color}"/>')


def bun(color):
    return lambda cx, hy, r: (circle(cx, hy - r * 1.15, r * 0.5, color)
                              + f'<path d="M{cx - r} {hy} A{r} {r} 0 0 1 {cx + r} {hy} L{cx + r * 0.8} {hy - r * 0.2} L{cx - r * 0.8} {hy - r * 0.2} Z" fill="{color}"/>'
                              + f'<line x1="{cx - r * 0.2}" y1="{hy - r * 1.7}" x2="{cx + r * 0.5}" y2="{hy - r * 0.7}" stroke="#F4D03F" stroke-width="3"/>')


def curls(color):
    return lambda cx, hy, r: "".join(circle(cx + dx * r, hy - r * 0.75 + dy * r, r * 0.42, color)
                                     for dx, dy in [(-0.8, 0.2), (-0.4, -0.25), (0.1, -0.35), (0.6, -0.2), (0.9, 0.2)])


def beanie(color, ears=False):
    def f(cx, hy, r):
        s = f'<path d="M{cx - r * 1.05} {hy - r * 0.1} A{r * 1.05} {r * 1.1} 0 0 1 {cx + r * 1.05} {hy - r * 0.1} Z" fill="{color}"/>'
        s += rect(cx - r * 1.1, hy - r * 0.25, r * 2.2, r * 0.32, color, 4)
        if ears:
            s += poly([(cx - r * 0.95, hy - r * 0.6), (cx - r * 0.75, hy - r * 1.45), (cx - r * 0.25, hy - r * 0.95)], color)
            s += poly([(cx + r * 0.95, hy - r * 0.6), (cx + r * 0.75, hy - r * 1.45), (cx + r * 0.25, hy - r * 0.95)], color)
        else:
            s += circle(cx, hy - r * 1.15, r * 0.3, "#DDE7F3")
        return s
    return f


def fringe(color):
    return lambda cx, hy, r: (f'<path d="M{cx - r * 1.05} {hy + r * 0.1} A{r * 1.05} {r * 1.1} 0 0 1 {cx + r * 1.05} {hy} '
                              f'L{cx + r * 0.9} {hy + r * 0.25} L{cx - r * 0.1} {hy + r * 0.05} L{cx - r * 0.7} {hy + r * 0.35} Z" fill="{color}"/>')


def glasses(cx, hy, r, *_):
    return (f'<circle cx="{cx - r * 0.38}" cy="{hy + r * 0.05}" r="{r * 0.27}" fill="none" stroke="{INK}" stroke-width="2.5"/>'
            f'<circle cx="{cx + r * 0.38}" cy="{hy + r * 0.05}" r="{r * 0.27}" fill="none" stroke="{INK}" stroke-width="2.5"/>')


def neck_headphones(color):
    return lambda cx, hy, r, tt, th, bw: (f'<path d="M{cx - r * 0.9} {tt + 4} A{r} {r * 0.6} 0 0 0 {cx + r * 0.9} {tt + 4}" '
                                          f'fill="none" stroke="{color}" stroke-width="5"/>'
                                          + rect(cx - r * 1.1, tt - 2, 10, 16, color, 3) + rect(cx + r * 0.9, tt - 2, 10, 16, color, 3))


def head_headphones(color):
    return lambda cx, hy, r, *_: (f'<path d="M{cx - r * 1.1} {hy} A{r * 1.1} {r * 1.2} 0 0 1 {cx + r * 1.1} {hy}" fill="none" stroke="{color}" stroke-width="5"/>'
                                  + circle(cx - r * 1.1, hy + 2, r * 0.38, color) + circle(cx + r * 1.1, hy + 2, r * 0.38, color))


def headset_mic(cx, hy, r, *_):
    return (f'<path d="M{cx - r * 1.05} {hy - r * 0.2} A{r * 1.05} {r * 1.1} 0 0 1 {cx + r * 1.05} {hy - r * 0.2}" fill="none" stroke="{INK}" stroke-width="3"/>'
            + circle(cx + r * 1.05, hy, r * 0.25, INK)
            + f'<path d="M{cx + r * 1.05} {hy + r * 0.1} Q{cx + r * 0.9} {hy + r * 0.8} {cx + r * 0.3} {hy + r * 0.75}" fill="none" stroke="{INK}" stroke-width="2.5"/>')


def hood(color):
    return lambda cx, hy, r, tt, th, bw: f'<path d="M{cx - bw * 0.4} {tt + 6} Q{cx} {tt + 26} {cx + bw * 0.4} {tt + 6}" fill="none" stroke="{color}" stroke-width="9" stroke-linecap="round"/>'


def can(color):
    return lambda cx, hy, r, tt, th, bw: rect(cx + bw / 2 + 2, tt + th * 0.78, 12, 20, color, 3, f'stroke="{INK}" stroke-width="1"')


def vest_pockets(cx, hy, r, tt, th, bw):
    return (rect(cx - bw * 0.38, tt + th * 0.45, bw * 0.28, th * 0.22, "#B85F00", 4)
            + rect(cx + bw * 0.1, tt + th * 0.45, bw * 0.28, th * 0.22, "#B85F00", 4)
            + f'<line x1="{cx + bw * 0.2}" y1="{tt + th * 0.3}" x2="{cx + bw * 0.2}" y2="{tt + th * 0.5}" stroke="#F4D03F" stroke-width="3"/>')


def straps(cx, hy, r, tt, th, bw):
    return (rect(cx - bw * 0.3, tt, 8, th * 0.5, "#B85F00", 3) + rect(cx + bw * 0.3 - 8, tt, 8, th * 0.5, "#B85F00", 3)
            + rect(cx - bw * 0.3, tt + th * 0.45, bw * 0.6, th * 0.3, "#B85F00", 6))


def zipper(cx, hy, r, tt, th, bw):
    return f'<line x1="{cx}" y1="{tt + 4}" x2="{cx}" y2="{tt + th - 4}" stroke="{BLUE_LIGHT}" stroke-width="3"/>'


VERSIONS = [
    dict(
        key="A", title="The Studio Pair", sub="same age, colleagues, grounded",
        polly=dict(h=250, w=66, skin=SKIN[0], outfit=ORANGE, hair=bob("#2B1B12"), acc=[glasses, neck_headphones("#3A3A3A")]),
        rick=dict(h=300, w=58, skin=SKIN[1], outfit=BLUE, hair=curls("#1C120C"), acc=[hood(BLUE_LIGHT), can("#9BD15A")]),
        polly_note="27 · senior modeler · faceted bob, round glasses, oversized orange cardigan",
        rick_note="26 · rigger/animator · tall, curly hair, navy hoodie, energy drink",
        rick_lanky=1.25, polly_scale=1.0,
    ),
    dict(
        key="B", title="Mentor and Rookie", sub="big contrast in age and size (recommended)",
        polly=dict(h=300, w=86, skin=SKIN[2], outfit=ORANGE, hair=bun("#151010"), acc=[vest_pockets]),
        rick=dict(h=215, w=54, skin=SKIN[0], outfit=BLUE, hair=beanie(BLUE_LIGHT), acc=[zipper]),
        polly_note="38 · lead modeler · tall and sturdy, bun with a pencil, tool vest",
        rick_note="22 · junior animator · small and bouncy, pom-pom beanie, big jacket",
        rick_lanky=0.85, polly_scale=1.2,
    ),
    dict(
        key="C", title="Toy-Box Stylised", sub="chunky, cartoon proportions",
        polly=dict(h=215, w=84, skin=SKIN[0], outfit=ORANGE, hair=beanie(ORANGE, ears=True), acc=[straps, head_headphones("#3A3A3A")]),
        rick=dict(h=320, w=48, skin=SKIN[1], outfit=BLUE, hair=fringe("#101418"), acc=[headset_mic, zipper]),
        polly_note="24 · modeler · round, cat-ear beanie, overalls, big headphones",
        rick_note="25 · rigger/animator · noodle-limbed, long fringe, headset mic",
        rick_lanky=1.4, polly_scale=0.95,
    ),
]


def column(i, v):
    x0 = i * COL
    cx_p, cx_r = x0 + COL * 0.3, x0 + COL * 0.7
    out = [rect(x0 + 12, 70, COL - 24, H - 90, PANEL, 10)]
    out.append(text(x0 + COL / 2, 110, f"Version {v['key']}: {v['title']}", 24, TEXT, weight="700"))
    out.append(text(x0 + COL / 2, 136, v["sub"], 15, MUTED))
    # human row
    base = 470
    out.append(f'<line x1="{x0 + 30}" y1="{base + 2}" x2="{x0 + COL - 30}" y2="{base + 2}" stroke="#444" stroke-width="2"/>')
    p, r = v["polly"], v["rick"]
    out.append(human(cx_p, base, p["h"], p["w"], p["skin"], p["outfit"], p["hair"], p["acc"]))
    out.append(human(cx_r, base, r["h"], r["w"], r["skin"], r["outfit"], r["hair"], r["acc"]))
    out.append(text(cx_p, base + 30, "Polly (she/her)", 17, ORANGE, weight="700"))
    out.append(text(cx_r, base + 30, "Rick (he/him)", 17, BLUE_LIGHT, weight="700"))
    # notes (wrapped onto two lines at the middle dot)
    for j, (note, col) in enumerate([(v["polly_note"], ORANGE), (v["rick_note"], BLUE_LIGHT)]):
        y = base + 62 + j * 44
        head, _, tail = note.partition(" · ")
        mid, _, rest = tail.partition(" · ")
        out.append(text(x0 + 36, y, f"{'Polly' if j == 0 else 'Rick'}: {head} · {mid}", 13, col, "start", "600"))
        out.append(text(x0 + 36, y + 18, rest, 13, MUTED, "start"))
    # in-Blender row
    base2 = 900
    out.append(text(x0 + COL / 2, 668, "inside Blender", 14, MUTED))
    out.append(f'<line x1="{x0 + 30}" y1="{base2 + 2}" x2="{x0 + COL - 30}" y2="{base2 + 2}" stroke="#444" stroke-width="2"/>')
    out.append(mesh_form(cx_p, base2, v["polly_scale"]))
    out.append(armature_form(cx_r, base2, 1.0, v["rick_lanky"]))
    out.append(text(cx_p, base2 + 30, "mesh", 14, ORANGE))
    out.append(text(cx_r, base2 + 30, "armature", 14, BLUE_LIGHT))
    return "\n".join(out)


def main():
    parts = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W} {H}" width="{W}" height="{H}">',
             "<title>Polly and Rick: three concept versions</title>",
             rect(0, 0, W, H, BG),
             text(28, 44, "Polly &amp; Rick — character concepts (silhouette study)", 26, TEXT, "start", "700"),
             text(W - 28, 44, f"Polly = Blender orange {ORANGE} · Rick = Blender blue {BLUE}", 15, MUTED, "end")]
    for i, v in enumerate(VERSIONS):
        parts.append(column(i, v))
    parts.append("</svg>")
    out = Path(__file__).with_name("character-concepts.svg")
    out.write_text("\n".join(parts))
    print("wrote", out)


if __name__ == "__main__":
    main()
