"""Cắt ảnh tiệm Pierre's (ảnh chụp do người làm đồ án cung cấp) -> Assets/_Project/Art/Shop/
interior.png (nền 9x15 ô), counter.png (quầy vẽ đè trước NPC), pierre.png (16x32), portrait.png (64x64).
Chạy: python shop_art.py <thư mục chứa interior.png và pierre.png>"""
import os, sys
import numpy as np
from PIL import Image, ImageDraw

SRC = sys.argv[1]
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', '_Project', 'Art', 'Shop')
os.makedirs(OUT, exist_ok=True)

# ---- nền trong tiệm: xoá vòng khoanh đỏ rồi thu về đúng cỡ pixel của game (16 px / ô)
a = np.array(Image.open(os.path.join(SRC, 'interior.png')).convert('RGB')).astype(int)
r, g, b = a[..., 0], a[..., 1], a[..., 2]
mask = (r > 170) & (g < 85) & (b < 85) & (r - g > 110)
box = np.zeros_like(mask); box[68:178, 55:172] = True
mask &= box
grown = mask.copy()
for dy in (-2, -1, 0, 1, 2):
    for dx in (-2, -1, 0, 1, 2):
        grown |= np.roll(np.roll(mask, dy, 0), dx, 1)
todo = grown.copy()
while todo.any():                       # lấp dần từ mép vào bằng trung vị hàng xóm
    ys, xs = np.nonzero(todo)
    done = []
    for y, x in zip(ys, xs):
        ok = ~todo[y - 1:y + 2, x - 1:x + 2]
        if ok.sum() >= 3:
            a[y, x] = np.median(a[y - 1:y + 2, x - 1:x + 2][ok], axis=0)
            done.append((y, x))
    if not done:
        break
    for y, x in done:
        todo[y, x] = False
room = Image.fromarray(a.astype(np.uint8)).crop((8, 0, 282, 450)).resize((144, 240), Image.BOX).convert('RGBA')
# ảnh gốc bị cắt ở mép phải -> lấy gương tường trái làm tường phải
left = room.crop((0, 0, 9, 240)).transpose(Image.FLIP_LEFT_RIGHT)
for y0, y1 in ((0, 56), (96, 240)):
    room.paste(left.crop((0, y0, 9, y1)), (135, y0))
# cửa ra ở tường dưới (cột 5-6)
d = ImageDraw.Draw(room)
d.rectangle([80, 230, 111, 239], fill=(38, 20, 16, 255))
d.rectangle([82, 226, 109, 232], fill=(150, 70, 40, 255), outline=(70, 30, 20, 255))
for x in range(85, 108, 4):
    d.line([(x, 228), (x + 1, 230)], fill=(214, 140, 80, 255))
room.save(os.path.join(OUT, 'interior.png'))
room.crop((42, 62, 139, 92)).save(os.path.join(OUT, 'counter.png'))

# ---- Pierre: khung đứng quay mặt xuống (ảnh chụp phóng ~1.95 lần)
sheet = Image.open(os.path.join(SRC, 'pierre.png')).convert('RGB')
bg = np.array(sheet.getpixel((2, 2)))


def cut(x0, y0, w, h, ow, oh):
    out = Image.new('RGBA', (ow, oh), (0, 0, 0, 0))
    for j in range(oh):
        for i in range(ow):
            p = sheet.getpixel((int(x0 + (i + 0.5) * w / ow), int(y0 + (j + 0.5) * h / oh)))
            if np.abs(np.array(p) - bg).sum() > 45:
                out.putpixel((i, j), p + (255,))
    return out


man = cut(22.6, 7.8, 31.3, 62.6, 16, 32)
bb = man.getbbox()
fit = Image.new('RGBA', (16, 32), (0, 0, 0, 0))
fit.paste(man.crop(bb), ((16 - (bb[2] - bb[0])) // 2, 32 - (bb[3] - bb[1])))   # chân chạm đáy
fit.save(os.path.join(OUT, 'pierre.png'))
cut(150, 57, 126, 130, 64, 66).crop((0, 2, 64, 66)).save(os.path.join(OUT, 'portrait.png'))
print('ok', mask.sum(), bb)
