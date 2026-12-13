from PIL import Image
import mapkit as K
from mapkit import STAMPS, SKIP, CLEAN
from composites import TREE_NAMES

TREES = ['oak', 'oak2', 'town_tree', 'maple_t', 'oak', 'town_tree']
BEACH_TREES = ['palm_t', 'palm_t2', 'palm_s', 'palm_t', 'palm_t2']
PATHISH = set(K.DIRT) | {t for v in K.EDGE.values() for t in v} | set(K.COBBLE) | set(K.PLANK)
GRASSY = set(K.GRASS) | set(K.FLOWERS)
BUSHES = ['bush', 'bush2', 'bush']
_img = {}


def stamp_image(name):
    if name in _img:
        return _img[name]
    if name in TREE_NAMES:
        from composites import tree_img
        _img[name] = tree_img(name)
        return _img[name]
    sh, a, b, w, h, _ = STAMPS[name]
    im = Image.new('RGBA', (w * 16, h * 16))
    cl = K.cleaned(name) if name in CLEAN else None
    for dy in range(h):
        for dx in range(w):
            if cl is not None:
                t = cl.get((dx, dy))
                if t is None:
                    continue
            else:
                if (dx, dy) in SKIP.get(name, []):
                    continue
                t = K.tid(sh, a + dx, b + dy)
            im.alpha_composite(K.timg(t).convert('RGBA'), (dx * 16, dy * 16))
    _img[name] = im
    return im


class Forest:
    def __init__(self, m, trees=None):
        self.m = m
        self.trees = trees or TREES
        self.items = []
        self.trunks = set()
        self.keep_clear = []
        self.ground_ok = None

    def clear(self, x0, y0, x1, y1):
        self.keep_clear.append((x0, y0, x1, y1))

    def _blocked_zone(self, x, y):
        return any(a <= x < c and b <= y < d for a, b, c, d in self.keep_clear)

    def can(self, name, x, y, overlap=True):
        m = self.m
        _, _, _, w, h, solid = STAMPS[name]
        if x < 0 or y < 0 or x + w > m.w or y + h > m.h:
            return False
        for yy in range(y, y + h):
            for xx in range(x, x + w):
                if self._blocked_zone(xx, yy):
                    return False
                if m.L['decor'][yy][xx] != -1 or m.L['front'][yy][xx] != -1 or (xx, yy) in m.objcells:
                    return False
        im = stamp_image(name)
        is_bush = name not in TREE_NAMES
        for yy in range(y, y + h):
            for xx in range(x, x + w):
                if not im.crop(((xx - x) * 16, (yy - y) * 16, (xx - x) * 16 + 16, (yy - y) * 16 + 16)).getbbox():
                    continue
                g = m.L['ground'][yy][xx]
                if g in PATHISH:
                    return False
                if is_bush and g not in GRASSY:
                    return False
        for xx, yy in self._trunk_cells(name, x, y):
            if m.water[yy][xx] or m.block[yy][xx] or (xx, yy) in self.trunks:
                return False
                if self.ground_ok is not None and m.L['ground'][yy][xx] not in self.ground_ok:
                    return False
        return True

    def _trunk_cells(self, name, x, y):
        _, _, _, w, h, solid = STAMPS[name]
        if name in TREE_NAMES:
            return [(x + w // 2, y + h - 1)]
        im = stamp_image(name)
        return [(xx, yy) for yy in range(y + h - solid, y + h) for xx in range(x, x + w)
                if im.crop(((xx - x) * 16, (yy - y) * 16, (xx - x) * 16 + 16, (yy - y) * 16 + 16)).getbbox()]

    def tree(self, name, x, y):
        if not self.can(name, x, y):
            return False
        _, _, _, w, h, solid = STAMPS[name]
        self.items.append((name, x, y))
        self.trunks.update(self._trunk_cells(name, x, y))
        return True

    def try_any(self, x, y, names=None, tries=4):
        names = names or self.trees
        """Đặt một cây với gốc tại hàng y, cột trái gần x."""
        r = self.m.r
        for _ in range(tries):
            nm = r.choice(names)
            h = STAMPS[nm][4]
            if self.tree(nm, x + r.randrange(-1, 2), y - h + 1):
                return True
        return False

    def band(self, x0, x1, y0, y1, density=0.85, bushes=True):
        r = self.m.r
        rows = list(range(y1 - 1, y0 + 4, -2))
        for k, by in enumerate(rows):
            x = x0 - 1 + (k % 2) * 1 + r.randrange(0, 2)
            while x < x1:
                if r.random() < density:
                    for _ in range(6):
                        nm = r.choice(self.trees)
                        yt = by - STAMPS[nm][4] + 1 - r.randrange(0, 2)
                        if yt >= y0 and self.tree(nm, x + r.randrange(-1, 2), yt):
                            break
                x += 2 + r.randrange(0, 2)
        if bushes:
            for x in range(x0, x1, 2):
                if r.random() < 0.55:
                    nm = r.choice(BUSHES)
                    self.tree(nm, x + r.randrange(0, 2), y1 - STAMPS[nm][4] + r.randrange(0, 2))

    def column(self, x0, x1, y0, y1, density=0.85):
        r = self.m.r
        for by in range(y0 + 6, y1 + 1, 2):
            x = x0 - 1 + r.randrange(0, 2) + (by % 4 == 0)
            while x < x1:
                if r.random() < density:
                    for _ in range(6):
                        nm = r.choice(self.trees)
                        if self.tree(nm, x + r.randrange(-1, 2), by - STAMPS[nm][4] + 1 - r.randrange(0, 2)):
                            break
                x += 2 + r.randrange(0, 2)

    def cluster(self, cx, cy, n=4, rad=3, bushes=2):
        r = self.m.r
        placed = 0
        for _ in range(n * 12):
            if placed >= n:
                break
            x = cx + r.randrange(-rad, rad + 1)
            y = cy + r.randrange(-rad // 2 - 1, rad // 2 + 2)
            nm = r.choice(self.trees)
            if self.tree(nm, x - 1, y - STAMPS[nm][4] + 1):
                placed += 1
        for _ in range(bushes * 10):
            if bushes <= 0:
                break
            nm = r.choice(BUSHES)
            x = cx + r.randrange(-rad - 1, rad + 2)
            y = cy + r.randrange(-1, 3)
            if self.tree(nm, x, y - STAMPS[nm][4] + 1):
                bushes -= 1

    def scatter(self, x0, y0, x1, y1, n, names=None):
        names = names or self.trees
        """Vài cây lẻ rải rác trong khung (gốc trong khung)."""
        r = self.m.r
        for _ in range(n * 15):
            if n <= 0:
                break
            nm = r.choice(names)
            x = r.randrange(x0, max(x0 + 1, x1 - STAMPS[nm][3]))
            y = r.randrange(y0, y1) - STAMPS[nm][4] + 1
            if self.tree(nm, x, y):
                n -= 1

    def paint(self):
        for name, x, y in self.items:
            self.m.add_obj(name, x, y, trunks=self._trunk_cells(name, x, y))
