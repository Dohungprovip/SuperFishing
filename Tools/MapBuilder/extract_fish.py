"""Cắt thêm 20 con cá (fish_31..50) và 4 lưỡi câu (hook_*) từ src/fish_sheet.png."""
import os, json
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, '..', '..', 'Assets', '_Project', 'Art', 'Sprites'))
S0 = Image.open(os.path.join(HERE, 'src', 'fish_sheet.png')).convert('RGBA')
S = np.array(S0)
a = S[..., 3] > 0
lab, _ = ndi.label(ndi.binary_dilation(a, iterations=1))
lab = lab * a
comps = [(sl[0].start, sl[1].start, sl[0].stop - sl[0].start, sl[1].stop - sl[1].start)
         for sl in ndi.find_objects(lab)]


def at(y, x):
    for c in comps:
        if c[0] == y and c[1] == x:
            return c
    raise KeyError((y, x))


def save(c, path):
    y, x, h, w = c
    out = Image.new('RGBA', (16, 16), (0, 0, 0, 0))
    out.alpha_composite(S0.crop((x, y, x + w, y + h)), ((16 - w) // 2, (16 - h) // 2))
    os.makedirs(os.path.dirname(path), exist_ok=True)
    out.save(path)


# (y, x) của các con cá trong sheet -> fish_31..50
FISH = [(6, 8), (28, 237), (28, 260), (51, 97), (51, 121), (51, 166), (52, 210), (53, 235),
        (53, 257), (77, 5), (74, 118), (75, 165), (76, 187), (76, 233), (101, 49),
        (101, 69), (100, 116), (102, 187), (102, 212), (103, 236)]
# 4 lưỡi câu: sắt, phao xanh, móc vàng, mồi giả xanh
HOOKS = {'sat': (180, 7), 'phao': (182, 117), 'vang': (177, 186), 'mồi': (179, 207)}
HOOKS = {'sat': (180, 7), 'phao': (182, 117), 'vang': (177, 186), 'moi': (179, 207)}

for i, (y, x) in enumerate(FISH):
    save(at(y, x), os.path.join(ROOT, 'Fish', 'fish_%02d.png' % (31 + i)))
for name, (y, x) in HOOKS.items():
    save(at(y, x), os.path.join(ROOT, 'Equipment', 'hook_%s.png' % name))
print('ok')
