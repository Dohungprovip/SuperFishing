"""Tạo icon cho 3 dây câu, 3 phao, 3 mồi mới bằng cách đổi màu / tái dùng icon có sẵn -> Art/Sprites/Items.
Chạy: python tackle_art.py"""
import os, colorsys
from PIL import Image

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', '_Project', 'Art', 'Sprites'))
ITEMS = os.path.join(ROOT, 'Items')


def load(p):
    return Image.open(p).convert('RGBA')


def recolor(im, hue, sat_mul=1.0, val_mul=1.0, only_sat_over=0.25):
    """Đổi tông màu các điểm ảnh có màu (bỏ qua trắng/xám/viền đen) sang `hue` (0..1)."""
    out = im.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            if a == 0:
                continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if s < only_sat_over:
                continue
            r2, g2, b2 = colorsys.hsv_to_rgb(hue, min(1, s * sat_mul), min(1, v * val_mul))
            px[x, y] = (int(r2 * 255), int(g2 * 255), int(b2 * 255), a)
    return out


def tint_all(im, rgb, amount):
    """Pha cả bức sang một màu (dùng cho cuộn dây vốn là xám trắng)."""
    out = im.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            if a == 0 or (r < 70 and g < 60 and b < 60):   # giữ viền tối
                continue
            px[x, y] = (int(r + (rgb[0] - r) * amount), int(g + (rgb[1] - g) * amount),
                        int(b + (rgb[2] - b) * amount), a)
    return out


spool = load(os.path.join(ITEMS, 'day_cuoc.png'))
bobber = load(os.path.join(ITEMS, 'phao_go.png'))

# ----- dây câu: cước (có sẵn), bện xanh, thép, tơ vàng
tint_all(spool, (80, 190, 90), 0.75).save(os.path.join(ITEMS, 'day_ben.png'))
tint_all(spool, (90, 120, 200), 0.7).save(os.path.join(ITEMS, 'day_thep.png'))
tint_all(spool, (250, 200, 60), 0.85).save(os.path.join(ITEMS, 'day_to_vang.png'))

# ----- phao: gỗ (đỏ, có sẵn), xanh, vàng, tím
recolor(bobber, 0.58).save(os.path.join(ITEMS, 'phao_xanh.png'))
recolor(bobber, 0.13, 1.0, 1.15).save(os.path.join(ITEMS, 'phao_vang.png'))
recolor(bobber, 0.78).save(os.path.join(ITEMS, 'phao_tim.png'))

# ----- mồi: giun (có sẵn), bánh mì, cơm nắm, tôm
load(os.path.join(ITEMS, 'banh_mi.png')).save(os.path.join(ITEMS, 'moi_banh_mi.png'))
load(os.path.join(ITEMS, 'com_nam.png')).save(os.path.join(ITEMS, 'moi_com.png'))
load(os.path.join(ROOT, 'Fish', 'fish_49.png')).save(os.path.join(ITEMS, 'moi_tom.png'))
print('ok')
