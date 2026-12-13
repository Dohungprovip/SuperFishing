from PIL import Image


def clinic_store(town):
    o = Image.new('RGBA', (15 * 16, 11 * 16))
    o.alpha_composite(town.crop((0, 11 * 16, 15 * 16, 20 * 16)), (0, 32))
    o.alpha_composite(town.crop((436, 160, 512, 176)), (116, 16))
    px = o.load()
    y0 = 32

    L = R = 54
    while L - 1 >= 0 and px[L - 1, y0][3] > 0:
        L -= 1
    while R + 1 < 100 and px[R + 1, y0][3] > 0:
        R += 1
    outline = px[L, y0 + 2]
    k = 1
    while L + k <= R - k:
        y = y0 - k
        for x in range(L + k, R - k + 1):
            src = px[x, y0 + 4]
            px[x, y] = src if src[3] else px[x, y0]
        px[L + k, y] = outline
        px[R - k, y] = outline
        k += 1

    L2 = 100
    while L2 - 1 > R + 2 and px[L2 - 1, y0][3] > 0:
        L2 -= 1
    outline2 = px[L2, y0 + 2]
    for k in range(1, 17):
        y = y0 - k
        if L2 + k >= 116:
            break
        for x in range(L2 + k, 117):
            if px[x, y][3] == 0:
                px[x, y] = px[x, y0 + 4]
        px[L2 + k, y] = outline2
    return o


import os
_TREE_SRC = os.path.join(os.path.dirname(__file__), 'src', 'trees.png')
_tree_sheet = None
_GREEN, _GREEN_MOSS, _TEAL, _TEAL_MOSS = (0, 0, 86), (96, 0, 86), (145, 0, 86), (241, 0, 86)
_PALM_S, _PALM, _PALM_C = (0, 1125, 1212), (96, 1110, 1212), (145, 1110, 1212)
TREE_SRC = {
    'oak': _GREEN, 'oak2': _GREEN_MOSS, 'town_tree': _TEAL, 'maple_t': _TEAL_MOSS,
    'pine': _GREEN, 'oak_big': _GREEN_MOSS, 'leafy_y': _TEAL,
    'palm_s': _PALM_S, 'palm_t': _PALM, 'palm_t2': _PALM_C, 'jungle': _PALM, 'jungle2': _PALM_C,
}
TREE_NAMES = set(TREE_SRC)


def _sheet():
    global _tree_sheet
    if _tree_sheet is None:
        _tree_sheet = Image.open(_TREE_SRC).convert('RGBA')
    return _tree_sheet


def tree_size(name):
    x, y0, y1 = TREE_SRC[name]
    bb = _sheet().crop((x, y0, x + 48, y1)).getbbox()
    return 3, -(-(bb[3] - bb[1]) // 16)


def tree_img(name):
    x, y0, y1 = TREE_SRC[name]
    crop = _sheet().crop((x, y0, x + 48, y1))
    bb = crop.getbbox()
    crop = crop.crop((0, bb[1], 48, bb[3]))
    w, h = tree_size(name)
    o = Image.new('RGBA', (48, h * 16))
    o.alpha_composite(crop, (0, h * 16 - crop.height))
    return o


COMPOSITES = {
    'clinic_store': (clinic_store, 'town', 3),
}
for _n in TREE_SRC:
    COMPOSITES[_n] = ((lambda n: (lambda _sheet: tree_img(n)))(_n), 'town', 1)
