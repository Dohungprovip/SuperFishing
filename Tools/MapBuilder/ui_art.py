"""Vẽ pixel-art cho UI (khung gỗ, giấy da, nút, thanh câu) -> Assets/_Project/Art/UI.
Chạy: python ui_art.py   (sau đó Unity: FishingGame > Build Everything)"""
import os
from PIL import Image

OUT_DIR = os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', '_Project', 'Art', 'UI')
OUT = (43, 26, 12, 255)
WOOD_D = (96, 58, 27, 255); WOOD = (143, 92, 44, 255); WOOD_L = (190, 132, 68, 255); WOOD_LL = (222, 168, 98, 255)
PARCH = (243, 222, 164, 255); PARCH_S = (226, 196, 134, 255); PARCH_SS = (200, 164, 104, 255)
GOLD = (247, 200, 70, 255); GOLD_D = (183, 128, 28, 255)
CLEAR = (0, 0, 0, 0)


def canvas(w, h, c=CLEAR):
    return Image.new('RGBA', (w, h), c)


def rect(im, x0, y0, x1, y1, c):
    for y in range(y0, y1):
        for x in range(x0, x1):
            im.putpixel((x, y), c)


def round_corners(im):
    w, h = im.size
    for x, y in ((0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1)):
        im.putpixel((x, y), CLEAR)


def save(im, name):
    os.makedirs(OUT_DIR, exist_ok=True)
    im.save(os.path.join(OUT_DIR, name))


def wood_frame(w, h, thick, inner):
    """Khung gỗ có viền đen, 3 tầng sáng-vừa-tối; inner = màu ruột (None = trong suốt)."""
    im = canvas(w, h, OUT)
    rect(im, 1, 1, w - 1, h - 1, WOOD)
    rect(im, 1, 1, w - 1, 2, WOOD_LL); rect(im, 1, 1, 2, h - 1, WOOD_LL)           # sáng trên/trái
    rect(im, 2, 2, w - 2, 3, WOOD_L); rect(im, 2, 2, 3, h - 2, WOOD_L)
    rect(im, 1, h - 2, w - 1, h - 1, WOOD_D); rect(im, w - 2, 1, w - 1, h - 1, WOOD_D)  # tối dưới/phải
    t = thick
    rect(im, t - 1, t - 1, w - t + 1, h - t + 1, OUT)                              # viền trong
    rect(im, t, t, w - t, h - t, inner if inner else CLEAR)
    round_corners(im)
    return im


def parchment_panel():
    im = wood_frame(32, 32, 6, PARCH)
    rect(im, 6, 6, 26, 7, PARCH_SS); rect(im, 6, 6, 7, 26, PARCH_SS)               # bóng trong
    rect(im, 7, 7, 25, 8, PARCH_S); rect(im, 7, 7, 8, 25, PARCH_S)
    return im


def dark_panel():
    im = canvas(16, 16, OUT)
    rect(im, 1, 1, 15, 15, GOLD_D)
    rect(im, 2, 2, 14, 14, (36, 23, 13, 232))
    rect(im, 2, 2, 14, 3, (255, 236, 170, 40)); rect(im, 2, 2, 3, 14, (255, 236, 170, 24))
    round_corners(im)
    return im


def button():
    im = canvas(16, 16, OUT)
    rect(im, 1, 1, 15, 15, WOOD_L)
    rect(im, 1, 1, 15, 3, WOOD_LL)
    rect(im, 1, 8, 15, 15, WOOD)
    rect(im, 1, 13, 15, 15, WOOD_D)
    rect(im, 1, 1, 2, 14, WOOD_LL)
    round_corners(im)
    return im


def track_frame():
    """Khung dài của thanh câu: gỗ dày, ruột trong suốt để thấy nước phía sau."""
    return wood_frame(16, 16, 5, None)


def water_gradient():
    im = canvas(4, 64)
    top, bot = (92, 190, 235), (24, 84, 170)
    for y in range(64):
        k = y / 63
        c = tuple(int(top[i] + (bot[i] - top[i]) * k) for i in range(3)) + (255,)
        for x in range(4):
            im.putpixel((x, y), c)
    for y in range(3, 64, 7):                       # vệt sóng nhạt
        for x in (0, 1):
            im.putpixel((x, y), (190, 232, 250, 255))
    return im


def catch_bar():
    im = canvas(12, 12, (22, 88, 36, 255))
    rect(im, 1, 1, 11, 11, (102, 214, 92, 255))
    rect(im, 1, 1, 11, 3, (178, 250, 150, 255)); rect(im, 1, 1, 3, 11, (150, 238, 128, 255))
    rect(im, 9, 3, 11, 11, (66, 170, 70, 255)); rect(im, 3, 9, 11, 11, (66, 170, 70, 255))
    round_corners(im)
    return im


def progress_frame():
    im = canvas(8, 8, OUT)
    rect(im, 1, 1, 7, 7, (58, 38, 22, 255))
    rect(im, 1, 1, 7, 2, (30, 18, 10, 255))
    round_corners(im)
    return im


def divider():
    im = canvas(48, 5)
    for x in range(48):
        im.putpixel((x, 2), GOLD_D)
    for x in range(6, 42):
        im.putpixel((x, 1), GOLD); im.putpixel((x, 3), GOLD_D)
    for x, y in ((24, 0), (24, 4), (23, 1), (25, 1), (23, 3), (25, 3)):
        im.putpixel((x, y), GOLD)
    return im


def white():
    return canvas(8, 8, (255, 255, 255, 255))


if __name__ == '__main__':
    for name, im in {
        'panel_parchment.png': parchment_panel(), 'panel_dark.png': dark_panel(), 'button.png': button(),
        'track_frame.png': track_frame(), 'water_gradient.png': water_gradient(), 'catch_bar.png': catch_bar(),
        'progress_frame.png': progress_frame(), 'divider.png': divider(),
    }.items():
        save(im, name)
    print('UI art ->', os.path.abspath(OUT_DIR))
