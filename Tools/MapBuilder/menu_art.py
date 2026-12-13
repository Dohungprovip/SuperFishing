"""Vẽ màn hình chính kiểu Stardew (pixel art) -> Assets/_Project/Art/Menu/
bg.png 320x180 (trời, núi, biển, cầu gỗ), cloud.png, logo.png (biển gỗ SUPER FISHING).
Chạy: python menu_art.py"""
import os, math, random
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.normpath(os.path.join(HERE, '..', '..', 'Assets', '_Project', 'Art'))
OUT = os.path.join(ART, 'Menu')
os.makedirs(OUT, exist_ok=True)
random.seed(5)
W, H = 320, 180


def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3)) + (255,)


bg = Image.new('RGBA', (W, H))
d = ImageDraw.Draw(bg)
# trời: các dải màu kiểu pixel
for y in range(0, 108):
    d.line([(0, y), (W, y)], fill=lerp((62, 126, 214), (176, 226, 244), (y // 6 * 6) / 108))
# mặt trời
d.ellipse([250, 22, 270, 42], fill=(255, 236, 150, 255))
d.ellipse([253, 25, 267, 39], fill=(255, 250, 205, 255))


def ridge(base, amp, color, light, freq, phase):
    for x in range(W):
        y = int(base - amp * (0.6 * math.sin(x * freq + phase) + 0.4 * math.sin(x * freq * 2.7 + phase * 2)) + random.choice([0, 0, 1]))
        d.line([(x, y), (x, 112)], fill=color)
        d.line([(x, y), (x, y + 1)], fill=light)


ridge(78, 16, (92, 120, 178, 255), (140, 168, 214, 255), 0.031, 1.0)
ridge(92, 12, (62, 112, 120, 255), (98, 150, 146, 255), 0.043, 4.0)
ridge(104, 7, (48, 110, 72, 255), (90, 156, 86, 255), 0.06, 2.0)
# rặng thông
for x in range(-4, W, 7):
    base = 108 + random.randint(-2, 2)
    h = random.randint(8, 15)
    for i in range(h):
        half = 1 + i * 4 // h + (i % 3 == 0)
        d.line([(x - half, base - h + i), (x + half, base - h + i)], fill=(30, 82, 58, 255))
        d.point((x - half, base - h + i), fill=(66, 128, 76, 255))
# biển
for y in range(110, H):
    d.line([(0, y), (W, y)], fill=lerp((72, 164, 214), (28, 84, 160), (y - 110) / (H - 110)))
d.line([(0, 110), (W, 110)], fill=(196, 236, 244, 255))
for _ in range(190):
    y = random.randint(113, H - 2)
    x = random.randint(0, W)
    n = 2 + (y - 110) // 14
    d.line([(x, y), (x + n, y)], fill=(150, 214, 240, 255) if random.random() < 0.6 else (226, 248, 252, 255))
# phản chiếu mặt trời
for y in range(113, 160, 4):
    d.line([(256 - (y - 110) // 6, y), (264 + (y - 110) // 6, y)], fill=(255, 240, 170, 255))

# cầu gỗ + người câu (góc phải)
K = (43, 26, 12, 255)
for px in (214, 250, 292):
    d.rectangle([px, 146, px + 6, 179], fill=(110, 70, 36, 255), outline=K)
d.rectangle([204, 138, W, 149], fill=(178, 118, 62, 255), outline=K)
d.line([(205, 139), (W, 139)], fill=(214, 156, 90, 255))
for x in range(204, W, 12):
    d.line([(x, 139), (x, 148)], fill=(128, 82, 42, 255))

sheet = Image.open(os.path.join(ART, 'Sprites', 'Characters', 'x1', 'ngu_dan_fishing.png')).convert('RGBA')
man = sheet.crop((4 * 48, 48, 5 * 48, 96))        # hàng 2 = quay trái, ô 4 = đang chờ
bbox = man.getbbox()
feet_y = 45
bg.alpha_composite(man, (232 - 24, 141 - feet_y))
# dây câu + phao
ty = min(y for y in range(48) if man.getpixel((bbox[0], y))[3] > 0)   # đầu cần = điểm trái nhất
tip = (232 - 24 + bbox[0], 141 - feet_y + ty)
bob = (176, 158)
d = ImageDraw.Draw(bg)
prev = tip
for i in range(1, 21):
    t = i / 20
    p = (round(tip[0] + (bob[0] - tip[0]) * t), round(tip[1] + (bob[1] - tip[1]) * t * t))
    d.line([prev, p], fill=(240, 246, 250, 255))
    prev = p
d.ellipse([bob[0] - 2, bob[1] - 2, bob[0] + 2, bob[1] + 2], fill=(214, 60, 50, 255), outline=K)
d.line([(bob[0] - 7, bob[1] + 3), (bob[0] + 7, bob[1] + 3)], fill=(226, 248, 252, 255))
bg.save(os.path.join(OUT, 'bg.png'))

# mây (cuộn ngang trong game)
cl = Image.new('RGBA', (W, 60), (0, 0, 0, 0))
c = ImageDraw.Draw(cl)
for cx, cy, s in [(30, 30, 1.2), (130, 16, 0.8), (205, 42, 1.0), (285, 22, 0.7)]:
    parts = [(-22, 0, 11), (-8, -6, 14), (9, -3, 12), (22, 2, 8), (0, 3, 13)]
    for col, off in [((196, 220, 244, 255), 3), ((255, 255, 255, 255), 0)]:
        for dx, dy, r in parts:
            x, y, r = cx + dx * s, cy + dy * s + off, r * s
            c.ellipse([x - r, y - r * 0.6, x + r, y + r * 0.6], fill=col)
cl.save(os.path.join(OUT, 'cloud.png'))

# logo: biển gỗ + chữ pixel
FONT = {
    'S': ['.####', '##...', '##...', '.###.', '...##', '...##', '####.'],
    'U': ['##.##', '##.##', '##.##', '##.##', '##.##', '##.##', '.###.'],
    'P': ['####.', '##.##', '##.##', '####.', '##...', '##...', '##...'],
    'E': ['#####', '##...', '##...', '####.', '##...', '##...', '#####'],
    'R': ['####.', '##.##', '##.##', '####.', '####.', '##.##', '##.##'],
    'F': ['#####', '##...', '##...', '####.', '##...', '##...', '##...'],
    'I': ['####', '.##.', '.##.', '.##.', '.##.', '.##.', '####'],
    'H': ['##.##', '##.##', '##.##', '#####', '##.##', '##.##', '##.##'],
    'N': ['##..##', '###.##', '###.##', '######', '##.###', '##.###', '##..##'],
    'G': ['.####', '##...', '##...', '##.##', '##.##', '##.##', '.####'],
}


def word(text, scale):
    w = sum(len(FONT[ch][0]) + 1 for ch in text) - 1
    m = Image.new('L', (w, 7), 0)
    x = 0
    for ch in text:
        for y, row in enumerate(FONT[ch]):
            for i, v in enumerate(row):
                if v == '#':
                    m.putpixel((x + i, y), 255)
        x += len(FONT[ch][0]) + 1
    return m.resize((w * scale, 7 * scale), Image.NEAREST)


logo = Image.new('RGBA', (168, 74), (0, 0, 0, 0))
g = ImageDraw.Draw(logo)
g.rectangle([4, 6, 163, 69], fill=(166, 100, 48, 255), outline=K)
g.rectangle([5, 7, 162, 68], outline=(222, 160, 84, 255))
g.rectangle([8, 10, 159, 65], outline=K)
g.rectangle([9, 11, 158, 64], fill=(132, 76, 38, 255))
for y in (28, 46):
    g.line([(9, y), (158, y)], fill=(104, 58, 30, 255))
for nx, ny in [(12, 14), (155, 14), (12, 61), (155, 61)]:
    g.rectangle([nx - 1, ny - 1, nx + 1, ny + 1], fill=(252, 214, 120, 255), outline=K)


def stamp(mask, x, y):
    fill = Image.new('RGBA', mask.size)
    fd = ImageDraw.Draw(fill)
    for yy in range(mask.height):
        fd.line([(0, yy), (mask.width, yy)], fill=lerp((255, 244, 160), (240, 150, 40), yy / mask.height))
    for dx in (-2, -1, 0, 1, 2):
        for dy in (-2, -1, 0, 1, 2, 3):
            logo.paste(Image.new('RGBA', mask.size, K), (x + dx, y + dy), mask)
    logo.paste(fill, (x, y), mask)


a, b = word('SUPER', 3), word('FISHING', 3)
stamp(a, (168 - a.width) // 2, 15)
stamp(b, (168 - b.width) // 2, 41)
logo.save(os.path.join(OUT, 'logo.png'))
print('ok', bg.size, logo.size, a.width, b.width)
