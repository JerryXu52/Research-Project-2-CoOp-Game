"""
Cuts the MEOW-MUNCH logo (Blender/logo/meow_munch_logo.png) into separate pieces for LevelBillboard:
the 8 big letters, the paw standing in for the O, the dash, the 4 little paw prints and the tagline,
plus a cream rounded board. Writes Assets/Art/Kit/Resources/Billboard/LogoAtlas.png + LogoPieces.json.

    python Blender/make_logo_atlas.py        (needs numpy, scipy, Pillow)

If the logo changes, check the component ids printed by --list and update GROUPS.
"""
import json, os, sys
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "logo", "meow_munch_logo.png")
OUT = os.path.join(os.path.dirname(HERE), "Assets", "Art", "Kit", "Resources", "Billboard")
BG = np.array([255., 244., 230.])     # the board's cream

GROUPS = {'M1': [18], 'E': [19], 'Paw': [25, 26, 27, 28, 30], 'W': [20], 'Dash': [29], 'M2': [21], 'U': [22],
          'N': [23], 'C': [17], 'H': [24], 'Toe1': [10, 12, 14, 16], 'Toe2': [2, 4, 6, 9], 'Toe3': [8, 11, 13, 15],
          'Toe4': [1, 3, 5, 7], 'Tagline': list(range(31, 47))}
KINDS = {'Paw': 'paw', 'Dash': 'dash', 'Tagline': 'tag'}

src = np.array(Image.open(SRC).convert('RGB')).astype(float)
H, W = src.shape[:2]
d = np.sqrt(((src - BG) ** 2).sum(-1))
lab, n = ndimage.label(d > 40)
if '--list' in sys.argv:
    for i, sl in enumerate(ndimage.find_objects(lab)):
        print(i + 1, 'x', sl[1].start, 'y', sl[0].start, 'w', sl[1].stop - sl[1].start, 'h', sl[0].stop - sl[0].start)
    sys.exit()

cells = []
for name, ids in GROUPS.items():
    m = ndimage.binary_dilation(np.isin(lab, ids), iterations=3)
    ys, xs = np.where(m)
    y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
    sub, mm = src[y0:y1, x0:x1], m[y0:y1, x0:x1]
    core = np.isin(lab[y0:y1, x0:x1], ids)
    col = sub[core].mean(0) if name != 'Tagline' else np.array([60., 44., 79.])
    v = col - BG
    a = np.clip(((sub - BG) @ v) / (v @ v), 0, 1) * mm          # coverage, from how far each pixel is from the board
    rgba = np.zeros((y1 - y0, x1 - x0, 4), np.uint8)
    rgba[..., :3] = col.astype(np.uint8)
    rgba[..., 3] = (a * 255).astype(np.uint8)
    cells.append((name, Image.fromarray(rgba), (int(x0), int(y0), int(x1 - x0), int(y1 - y0))))
board = Image.new('RGBA', (520, 150), (0, 0, 0, 0))
ImageDraw.Draw(board).rounded_rectangle([0, 0, 519, 149], radius=24, fill=(255, 244, 230, 255))
cells.append(('Board', board, (0, 0, W, H)))

AW, x, y, rowh, place = 1024, 0, 0, 0, {}
for name, img, _ in sorted(cells, key=lambda c: -c[1].height):     # shelf packing
    w, h = img.size
    if x + w + 4 > AW:
        x, y, rowh = 0, y + rowh + 4, 0
    place[name] = (x + 2, y + 2, w, h)
    x += w + 4
    rowh = max(rowh, h)
AH = 1 << int(np.ceil(np.log2(y + rowh + 4)))
atlas = Image.new('RGBA', (AW, AH), (0, 0, 0, 0))
pieces = []
for name, img, lr in cells:
    ax, ay, w, h = place[name]
    atlas.paste(img, (ax, ay))
    kind = 'board' if name == 'Board' else KINDS.get(name, 'toe' if name.startswith('Toe') else 'letter')
    pieces.append({'name': name, 'kind': kind, 'ax': ax, 'ay': ay, 'aw': w, 'ah': h,
                   'lx': lr[0], 'ly': lr[1], 'lw': lr[2], 'lh': lr[3]})
os.makedirs(OUT, exist_ok=True)
atlas.save(os.path.join(OUT, 'LogoAtlas.png'))
json.dump({'logoW': W, 'logoH': H, 'atlasW': AW, 'atlasH': AH, 'pieces': pieces},
          open(os.path.join(OUT, 'LogoPieces.json'), 'w'), indent=1)
print('wrote', len(pieces), 'pieces')
