"""Cắt các tileset / ảnh cây thành TỪNG VẬT THỂ nguyên vẹn (nhà, cây, đá, bàn ghế...)
-> Assets/_Project/Art/Sprites/Props/<sheet>/<sheet>_<tx>_<ty>_<w>x<h>.png
Kích thước luôn là bội số của 16 để đặt lên lưới map (1 ô = 16 px). Unity: FishingGame > Build Everything tạo prefab.
Chạy: python slice_props.py"""
import os, shutil
import numpy as np
from PIL import Image
from scipy import ndimage

HERE = os.path.dirname(__file__)
ART = os.path.join(HERE, '..', '..', 'Assets', '_Project', 'Art')
OUT = os.path.join(ART, 'Sprites', 'Props')
SHEETS = {  # tên: (file, ghép khe hở px, snap lưới 16)
    'beach': (os.path.join(ART, 'Tilesets', 'beach.png'), 0, True),
    'beach2': (os.path.join(ART, 'Tilesets', 'beach2.png'), 0, True),
    'outdoors': (os.path.join(ART, 'Tilesets', 'outdoors.png'), 0, True),
    'town': (os.path.join(ART, 'Tilesets', 'town.png'), 0, True),
    'trees': (os.path.join(HERE, 'src', 'trees.png'), 3, False),
}
MIN_PX, MAX_PX = 10, 300


def pad16(im, snap):
    w, h = im.size
    W, H = -(-w // 16) * 16, -(-h // 16) * 16
    out = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    out.alpha_composite(im, ((W - w) // 2, H - h))   # căn giữa ngang, sát đáy
    return out


def slice_sheet(name, path, gap, snap):
    src = Image.open(path).convert('RGBA')
    a = np.array(src)
    mask = a[:, :, 3] > 8
    lab, n = ndimage.label(ndimage.binary_dilation(mask, iterations=gap, structure=np.ones((3, 3))) if gap else mask,
                           structure=np.ones((3, 3)))
    d = os.path.join(OUT, name)
    shutil.rmtree(d, ignore_errors=True)
    os.makedirs(d)
    count = 0
    for i, sl in enumerate(ndimage.find_objects(lab), start=1):
        ys, xs = sl
        own = (lab[sl] == i) & mask[sl]
        if not own.any():
            continue
        yy, xx = np.nonzero(own)
        y0, y1 = ys.start + yy.min(), ys.start + yy.max() + 1
        x0, x1 = xs.start + xx.min(), xs.start + xx.max() + 1
        w, h = x1 - x0, y1 - y0
        if (w < MIN_PX and h < MIN_PX) or w > MAX_PX or h > MAX_PX:
            continue
        if snap:
            gx0, gy0 = x0 // 16 * 16, y0 // 16 * 16
            gx1, gy1 = -(-x1 // 16) * 16, -(-y1 // 16) * 16
            region = a[gy0:gy1, gx0:gx1].copy()
            keep = (lab[gy0:gy1, gx0:gx1] == i) | ~mask[gy0:gy1, gx0:gx1]   # bỏ phần của vật thể bên cạnh
            region[~keep] = 0
            im = Image.fromarray(region, 'RGBA')
            tx, ty, tw, th = gx0 // 16, gy0 // 16, (gx1 - gx0) // 16, (gy1 - gy0) // 16
        else:
            region = a[y0:y1, x0:x1].copy()
            region[~((lab[y0:y1, x0:x1] == i) & mask[y0:y1, x0:x1])] = 0
            im = pad16(Image.fromarray(region, 'RGBA'), False)
            tx, ty, tw, th = x0 // 16, y0 // 16, im.width // 16, im.height // 16
        im.save(os.path.join(d, f'{name}_{tx}_{ty}_{tw}x{th}.png'))
        count += 1
    return count


def curated():
    """Các vật thể đã chọn tay + làm sạch (dùng trong map): nhà, cầu tàu, cây... lưu trong Props/<sheet>/_<tên>.png"""
    import mapkit
    from stamps import STAMPS
    n = 0
    for name, (sh, a, b, w, h, _) in STAMPS.items():
        if name in mapkit.TREE_NAMES or name not in mapkit.COMPOSITES and sh not in SHEETS:
            continue
        ids = mapkit.cleaned(name)
        if not ids:
            continue
        im = Image.new('RGBA', (w * 16, h * 16), (0, 0, 0, 0))
        for (dx, dy), t in ids.items():
            im.alpha_composite(mapkit.timg(t).convert('RGBA'), (dx * 16, dy * 16))
        d = os.path.join(OUT, sh if sh in SHEETS else 'town')
        os.makedirs(d, exist_ok=True)
        im.save(os.path.join(d, f'_{name}_{w}x{h}.png'))
        n += 1
    return n


if __name__ == '__main__':
    for name, (path, gap, snap) in SHEETS.items():
        print(name, slice_sheet(name, path, gap, snap))
    print('curated', curated())
