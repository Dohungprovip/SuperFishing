"""Vẽ icon pixel-art 16x16 cho trang bị và thức ăn -> Assets/_Project/Art/Sprites/Items.
Chạy: python item_art.py"""
import os
from PIL import Image

OUT_DIR = os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', '_Project', 'Art', 'Sprites', 'Items')
K = (43, 26, 12, 255)           # viền
W1 = (143, 92, 44, 255); W2 = (190, 132, 68, 255)
G1 = (86, 140, 58, 255); G2 = (140, 190, 90, 255)
R1 = (200, 60, 50, 255); R2 = (240, 110, 90, 255)
Y1 = (247, 200, 70, 255); Y2 = (255, 235, 150, 255)
S1 = (210, 210, 220, 255); S2 = (150, 155, 175, 255)
B1 = (230, 190, 130, 255); B2 = (190, 140, 80, 255)
P1 = (240, 170, 170, 255); WH = (255, 255, 255, 255)
BR = (120, 70, 40, 255)


def img(rows, pal):
    im = Image.new('RGBA', (16, 16), (0, 0, 0, 0))
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch != '.':
                im.putpixel((x, y), pal[ch])
    return im


ICONS = {}
# cần tre: thân chéo từ dưới trái lên trên phải + dây
ICONS['can_tre'] = img([
    '..............kk',
    '.............kSk',
    '............kk.k',
    '...........kW.k.',
    '..........kW2k..',
    '.........kW1k...',
    '........kW2k....',
    '.......kW1k.....',
    '......kW2k......',
    '.....kW1k.......',
    '....kW2k........',
    '...kW1k.........',
    '..kYYk..........',
    '..kYk...........',
    '...k............',
    '................',
], dict(k=K, W=W1, S=S2, Y=Y1, **{'1': W1, '2': W2}))
# dây cước: cuộn
ICONS['day_cuoc'] = img([
    '................',
    '.....kkkkkk.....',
    '...kkSSSSSSkk...',
    '..kSSkkkkkkSSk..',
    '.kSSkSSSSSSkSSk.',
    '.kSkSSkkkkSSkSk.',
    '.kSkSkSSSSkSkSk.',
    '.kSkSkSkkSkSkSk.',
    '.kSkSkSSSSkSkSk.',
    '.kSkSSkkkkSSkSk.',
    '.kSSkSSSSSSkSSk.',
    '..kSSkkkkkkSSk..',
    '...kkSSSSSSkk...',
    '.....kkkkkk..kk.',
    '..............kk',
    '................',
], dict(k=K, S=S1))
# mồi giun
ICONS['moi_giun'] = img([
    '................',
    '................',
    '....kkkk........',
    '...kPPPPkkk.....',
    '..kPkPPPPPPk....',
    '..kPPPkkkPPk....',
    '...kkkk.kPPk....',
    '........kPPk.kk.',
    '..kkkk.kPPk.kPk.',
    '.kPPPPkPPPkkPPk.',
    '.kPkkPPPPPPPPk..',
    '.kPk.kkPPPPkk...',
    '..kk...kkkk.....',
    '................',
    '................',
    '................',
], dict(k=K, P=(236, 150, 150, 255)))
# phao gỗ: nửa đỏ nửa trắng
ICONS['phao_go'] = img([
    '.......kk.......',
    '.......kk.......',
    '......kRRk......',
    '.....kRrRRk.....',
    '....kRrRRRRk....',
    '....kRRRRRRk....',
    '....kkkkkkkk....',
    '....kWWWWWWk....',
    '....kWWWWSWk....',
    '.....kWWWWk.....',
    '......kkkk......',
    '.......kk.......',
    '.......kk.......',
    '................',
    '................',
    '................',
], dict(k=K, R=R1, r=R2, W=WH, S=S1))
# cơm nắm
ICONS['com_nam'] = img([
    '................',
    '................',
    '.......kk.......',
    '......kWWk......',
    '.....kWWWWk.....',
    '....kWWWWWWk....',
    '...kWWWWWWWWk...',
    '..kWWWWWWWWWWk..',
    '..kWWkkkkkkWWk..',
    '..kWWkGGGGkWWk..',
    '...kWkGGGGkWk...',
    '....kkkkkkkk....',
    '................',
    '................',
    '................',
    '................',
], dict(k=K, W=WH, G=(40, 70, 50, 255)))
# bánh mì
ICONS['banh_mi'] = img([
    '................',
    '................',
    '................',
    '....kkkkkkkk....',
    '..kkBBBBBBBBkk..',
    '.kBBkBBBkBBBBBk.',
    '.kBBBBkBBBBkBBk.',
    '.kBBBBBBBBBBBBk.',
    '.kBbbBBBBBBbbBk.',
    '..kkbbbbbbbbkk..',
    '....kkkkkkkk....',
    '................',
    '................',
    '................',
    '................',
    '................',
], dict(k=K, B=B1, b=B2))
# trà nóng
ICONS['tra_nong'] = img([
    '................',
    '....w..w..w.....',
    '.....w..w..w....',
    '....w..w..w.....',
    '..kkkkkkkkkk....',
    '..kWWWWWWWWkkk..',
    '..kWGGGGGGWkWk..',
    '..kWGGGGGGWk.Wk.',
    '..kWWWWWWWWkWk..',
    '...kWWWWWWWkk...',
    '....kkkkkkkk....',
    '................',
    '................',
    '................',
    '................',
    '................',
], dict(k=K, W=WH, G=(150, 100, 50, 255), w=(220, 220, 230, 255)))
# nước dừa
ICONS['nuoc_dua'] = img([
    '................',
    '..........kk....',
    '.........kYk....',
    '....kkkkkkWk....',
    '...kGGGGGGGGk...',
    '..kGGgGGGGgGGk..',
    '..kGGGGGGGGGGk..',
    '..kGgGGGGGGgGk..',
    '..kGGGGGGGGGGk..',
    '..kGGGgGGgGGGk..',
    '...kGGGGGGGGk...',
    '....kkkkkkkk....',
    '................',
    '................',
    '................',
    '................',
], dict(k=K, G=G2, g=G1, Y=R1, W=Y1))


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    for name, im in ICONS.items():
        im.save(os.path.join(OUT_DIR, name + '.png'))
    print('icons:', len(ICONS))


if __name__ == '__main__':
    main()
