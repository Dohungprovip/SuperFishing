"""Địa hình mượt cho bãi biển: đất/cát/cỏ vẽ ở độ phân giải pixel rồi cắt thành ô.
- Bờ biển cong, có viền bọt sóng và dải cát ướt.
- Mép cỏ mềm trên cát.
- Nước 3 tầng (nông / vừa / sâu) theo khoảng cách tới bờ, bậc thang như mẫu.
- Cầu tàu ghép từ ván dọc/ngang + cọc, vách đá cỏ.
"""
from collections import deque
from PIL import Image, ImageDraw, ImageFilter, ImageChops
import mapkit as K

SHALLOW = [K.tid('beach', 5, 5)]
MID = [K.tid('beach2', 7, 6)]
DEEP = [K.tid('beach', 7, 6)]


def _sea_tile():
    """Nước biển xanh tươi như ảnh mẫu: tô lại ô nước gốc."""
    im = K.timg(DEEP[0]).convert('RGBA')
    px = im.load()
    for y in range(16):
        for x in range(16):
            r, g, b, a = px[x, y]
            px[x, y] = (min(255, r + 25), min(255, int(g * 1.06)), min(255, int(b * 1.32) + 4), a)
    return K.custom_tid(im)

# ván cầu tàu (beach.png)
PIER_V = [K.tid('beach', 8, 17), K.tid('beach', 9, 17), K.tid('beach', 10, 17)]
PIER_V_ALT = [K.tid('beach', 8, 16), K.tid('beach', 9, 16), K.tid('beach', 10, 16)]
PIER_H = {(0, 'l'): K.tid('beach', 11, 27), (0, 'm'): K.tid('beach', 12, 27), (0, 'r'): K.tid('beach', 14, 27),
          (1, 'l'): K.tid('beach', 11, 28), (1, 'm'): K.tid('beach', 12, 28), (1, 'r'): K.tid('beach', 14, 28),
          (2, 'l'): K.tid('beach', 11, 29), (2, 'm'): K.tid('beach', 12, 29), (2, 'r'): K.tid('beach', 14, 29)}
POST_L, POST_R, POST_H = K.tid('beach', 8, 19), K.tid('beach', 10, 19), K.tid('beach', 11, 30)

# vách đá cỏ (outdoors.png 25..28, 28..31)
CLIFF = [[K.tid('outdoors', c, r) for c in (25, 26, 27, 28)] for r in (28, 29, 30, 31)]


class Terrain:
    """Gắn vào một Map: vẽ hình đất/cỏ rồi finalize()."""

    def __init__(self, m):
        self.m = m
        W, H = m.w * 16, m.h * 16
        self.land = Image.new('L', (W, H), 0)
        self.grass = Image.new('L', (W, H), 0)
        self.dl = ImageDraw.Draw(self.land)
        self.dg = ImageDraw.Draw(self.grass)
        self.pier_cells = {}
        self.cliffs = []

    # ---- hình (toạ độ theo ô, có thể lẻ)
    @staticmethod
    def _p(pts):
        return [(x * 16, y * 16) for x, y in pts]

    def land_poly(self, pts, v=255):
        self.dl.polygon(self._p(pts), fill=v)

    def land_rect(self, x0, y0, x1, y1, v=255):
        self.dl.rectangle([x0 * 16, y0 * 16, x1 * 16 - 1, y1 * 16 - 1], fill=v)

    def land_ellipse(self, cx, cy, rx, ry, v=255):
        self.dl.ellipse([(cx - rx) * 16, (cy - ry) * 16, (cx + rx) * 16, (cy + ry) * 16], fill=v)

    def water_poly(self, pts):
        self.land_poly(pts, 0)

    def river(self, pts, width):
        self.dl.line(self._p(pts), fill=0, width=int(width * 16), joint='curve')
        for x, y in pts:
            r = width * 8
            self.dl.ellipse([x * 16 - r, y * 16 - r, x * 16 + r, y * 16 + r], fill=0)

    def grass_poly(self, pts):
        self.dg.polygon(self._p(pts), fill=255)

    def grass_rect(self, x0, y0, x1, y1):
        self.dg.rectangle([x0 * 16, y0 * 16, x1 * 16 - 1, y1 * 16 - 1], fill=255)

    def grass_ellipse(self, cx, cy, rx, ry):
        self.dg.ellipse([(cx - rx) * 16, (cy - ry) * 16, (cx + rx) * 16, (cy + ry) * 16], fill=255)

    # ---- cầu tàu
    def pier_v(self, x, y0, y1):
        """Cầu dọc rộng 3 ô, cột trái tại x, từ hàng y0 đến y1 (không gồm y1)."""
        for y in range(y0, y1):
            for i in range(3):
                self.pier_cells.setdefault((x + i, y), ('v', i))

    def pier_h(self, x0, x1, y):
        """Cầu ngang cao 3 ô, hàng trên tại y."""
        for x in range(x0, x1):
            for j in range(3):
                pos = 'l' if x == x0 else 'r' if x == x1 - 1 else 'm'
                self.pier_cells[(x, y + j)] = ('h', j, pos)

    def cliff(self, x0, x1, y):
        """Vách đá cao 4 ô, mép trên là cỏ, từ cột x0 đến x1 (không gồm x1)."""
        self.cliffs.append((x0, x1, y))

    # ---- dựng
    def finalize(self, blur=5):
        m = self.m
        r = m.r
        land = self.land.filter(ImageFilter.GaussianBlur(blur)).point(lambda v: 255 if v >= 128 else 0)
        grass = self.grass.filter(ImageFilter.GaussianBlur(4)).point(lambda v: 255 if v >= 128 else 0)
        grass = ImageChops.multiply(grass, land.filter(ImageFilter.MinFilter(5)))

        dil3 = land.filter(ImageFilter.MaxFilter(3))
        dil7 = land.filter(ImageFilter.MaxFilter(7))
        foam1 = ImageChops.subtract(dil3, land)
        foam2 = ImageChops.subtract(dil7, dil3)
        dil31 = land.filter(ImageFilter.MaxFilter(31))
        glow = ImageChops.subtract(dil31, dil7).filter(ImageFilter.GaussianBlur(4))   # vùng nước nông sáng dần
        wet = ImageChops.subtract(land, land.filter(ImageFilter.MinFilter(5)))
        gedge = ImageChops.subtract(grass, grass.filter(ImageFilter.MinFilter(3)))
        gshadow = ImageChops.subtract(grass.filter(ImageFilter.MaxFilter(3)), grass)

        W, H = land.size
        sand_full = Image.new('RGBA', (W, H))
        grass_full = Image.new('RGBA', (W, H))
        base_sand, base_grass = {}, {}
        for ty in range(m.h):
            for tx in range(m.w):
                s = r.choice(K.SAND); g = r.choice(K.GRASS)
                base_sand[(tx, ty)] = s; base_grass[(tx, ty)] = g
                sand_full.paste(K.timg(s), (tx * 16, ty * 16))
                grass_full.paste(K.timg(g), (tx * 16, ty * 16))

        def tinted(img, f):
            return Image.eval(img.convert('RGB'), lambda v: int(v * f)).convert('RGBA')

        over = Image.new('RGBA', (W, H))
        over.paste(sand_full, (0, 0), land)
        over.paste(tinted(sand_full, 0.86), (0, 0), wet)
        over.paste(tinted(sand_full, 0.80), (0, 0), gshadow)
        over.paste(grass_full, (0, 0), grass)
        over.paste(tinted(grass_full, 0.72), (0, 0), gedge)
        _lay = Image.new('RGBA', (W, H), (110, 215, 245, 255)); _lay.putalpha(glow.point(lambda v: v * 95 // 255)); over.alpha_composite(_lay)
        _lay = Image.new('RGBA', (W, H), (150, 235, 240, 255)); _lay.putalpha(foam2.point(lambda v: 170 if v else 0)); over.alpha_composite(_lay)
        _lay = Image.new('RGBA', (W, H), (245, 255, 255, 255)); _lay.putalpha(foam1.point(lambda v: 230 if v else 0)); over.alpha_composite(_lay)

        # mức đất theo ô
        sea = _sea_tile()
        lp = land.load()
        frac = {}
        for ty in range(m.h):
            for tx in range(m.w):
                n = sum(1 for yy in range(ty * 16, ty * 16 + 16, 2) for xx in range(tx * 16, tx * 16 + 16, 2) if lp[xx, yy])
                frac[(tx, ty)] = n / 64

        # khoảng cách (ô) tới đất -> tầng nước
        dist = {}
        q = deque()
        for c, f in frac.items():
            if f > 0.25:
                dist[c] = 0; q.append(c)
        while q:
            x, y = q.popleft()
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                c = (x + dx, y + dy)
                if m.inb(*c) and c not in dist:
                    dist[c] = dist[(x, y)] + 1; q.append(c)
        jit = {x: r.choice((-1, 0, 0, 1)) for x in range(m.w)}

        for ty in range(m.h):
            for tx in range(m.w):
                f = frac[(tx, ty)]
                d = dist.get((tx, ty), 99) + jit[tx // 3 * 3] if (tx // 3 * 3) in jit else dist.get((tx, ty), 99)
                # một màu nước xanh như ảnh mẫu; bọt sóng + viền sáng ở bờ tạo độ nông
                wt = sea
                tile = over.crop((tx * 16, ty * 16, tx * 16 + 16, ty * 16 + 16))
                empty = tile.getbbox() is None
                full_land = f >= 1.0 and tile.getchannel('A').getextrema()[0] == 255
                if full_land:
                    raw = tile.tobytes()
                    if raw == K.timg(base_grass[(tx, ty)]).tobytes():
                        t = base_grass[(tx, ty)]
                    elif raw == K.timg(base_sand[(tx, ty)]).tobytes():
                        t = base_sand[(tx, ty)]
                    else:
                        t = K.custom_tid(tile)
                    m.L['ground'][ty][tx] = t; m.L['ground2'][ty][tx] = -1
                else:
                    m.L['ground'][ty][tx] = wt
                    m.L['ground2'][ty][tx] = -1 if empty else K.custom_tid(tile)
                is_water = f < 0.5
                m.water[ty][tx] = is_water
                m.block[ty][tx] = is_water

        self._piers()
        self._cliffs()

    def _piers(self):
        m = self.m
        cells = self.pier_cells
        for (x, y), info in cells.items():
            if not m.inb(x, y):
                continue
            if info[0] == 'v':
                t = (PIER_V if (y % 3) else PIER_V_ALT)[info[1]]
            else:
                t = PIER_H[(info[1], info[2])]
            m.L['decor'][y][x] = t
            m.block[y][x] = False
            m.water[y][x] = False
        for (x, y), info in cells.items():
            below = (x, y + 1)
            if below in cells or not m.inb(*below) or not m.water[y + 1][x]:
                continue
            if info[0] == 'v' and info[1] in (0, 2):
                m.L['decor'][y + 1][x] = POST_L if info[1] == 0 else POST_R
            elif info[0] == 'h' and info[1] == 2 and x % 3 == 0:
                m.L['decor'][y + 1][x] = POST_H

    def _cliffs(self):
        m = self.m
        for x0, x1, y in self.cliffs:
            for x in range(x0, x1):
                col = 0 if x == x0 else 3 if x == x1 - 1 else 1 + (x % 2)
                for j in range(4):
                    if m.inb(x, y + j):
                        m.L['ground2'][y + j][x] = CLIFF[j][col]
                        m.block[y + j][x] = True
                        m.water[y + j][x] = False
