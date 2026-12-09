"""Tường bao quanh làng: vách đá + cao nguyên rừng phía bắc, rừng cây dày ở 3 phía còn lại,
chừa cổng phía đông cho đường ra Đường Ven Rừng."""
from mapkit import Map, GRASS, FLOWERS, LAYERS
from forest import Forest
from terrain import CLIFF



def wall_village(v, ox=7, oy=11, mb=7, gate_row=20, seed=77):
    """v: map làng gốc. Trả về map mới lớn hơn, làng nằm ở (ox, oy)."""
    W, H = v.w + ox + mb, v.h + oy + mb
    m = Map(v.id, v.name, W, H, seed)
    m.fill(0, 0, W, H, GRASS)
    for l in LAYERS:
        for y in range(v.h):
            for x in range(v.w):
                if v.L[l][y][x] != -1 or l == 'ground':
                    m.L[l][y + oy][x + ox] = v.L[l][y][x]
    for y in range(v.h):
        for x in range(v.w):
            m.block[y + oy][x + ox] = v.block[y][x]
            m.water[y + oy][x + ox] = v.water[y][x]
    for name, s in v.spawns.items():
        m.spawn(name, s['x'] + ox, s['y'] + oy)

    gy = gate_row + oy                          # hàng giữa của cổng đông
    m.path([(ox + v.w - 2, gy), (W - 1, gy)], 3)
    m.autotile()
    m.portal(W - 1, gy - 1, 1, 3, 'duong_noi', 'west')
    m.spawns['east'] = dict(x=W - 3, y=gy)


    # --- phía bắc: vách đá chạy hết chiều ngang, rừng trên cao nguyên
    cy = oy - 4
    for x in range(W):
        for j in range(4):
            m.L['ground2'][cy + j][x] = CLIFF[j][0 if x == 0 else 3 if x == W - 1 else 1 + x % 2]

    f = Forest(m)
    f.clear(ox + v.w - 3, gy - 3, W, gy + 4)            # cổng đông
    f.band(0, W, 0, cy)                                  # rừng trên vách đá
    f.column(0, ox + 1, cy, H - 1)                       # bìa rừng tây
    f.column(W - mb - 1, W, cy, H - 1)                   # bìa rừng đông
    f.band(0, W, H - mb - 2, H, bushes=False)            # bìa rừng nam (tán không che ngõ phía nam)
    # cây trong làng: cụm nhỏ trên bãi cỏ, không đứng trên đường
    f.ground_ok = set(GRASS + FLOWERS)
    f.clear(ox + 15, oy + 12, ox + 38, oy + 29)          # quảng trường
    for cx, cy2 in ((15, 9), (33, 9), (8, 29), (31, 31), (44, 9), (45, 31), (4, 17), (21, 30), (12, 16), (40, 22)):
        f.cluster(ox + cx, oy + cy2, n=2, rad=2, bushes=1)
    f.scatter(ox, oy, ox + v.w, oy + v.h, 6)
    f.ground_ok = None
    f.paint()

    def gate(x, y):
        return x >= ox + v.w - 1 and gy - 3 <= y <= gy + 3

    # chặn đi lại ở vùng rừng/vách đá (trừ cổng)
    for y in range(H):
        for x in range(W):
            if y < oy or x < ox or x >= W - mb or y >= H - mb:
                if not gate(x, y):
                    m.block[y][x] = True
    for y in range(gy - 1, gy + 2):
        for x in range(ox + v.w - 2, W):
            m.block[y][x] = False
    m.stamp('lamppost', W - mb - 1, gy - 5)
    m.stamp('lamppost', W - mb - 1, gy + 2)
    return m
