"""4 bãi biển: bờ cát cong, mép cỏ mềm (không vách đá), rặng dừa phía trên, cầu tàu, sông, đảo nhỏ.
Không đặt đồ vật lặt vặt (đá, thùng, thuyền, đèn...) cho bãi biển gọn như ảnh mẫu."""
from mapkit import Map
from terrain import Terrain
from forest import Forest, BEACH_TREES


def forced(m, items):
    for nm, x, y in items:
        m.stamp(nm, x, y)


def wave(x0, x1, y, amp=0.7, step=4, phase=0):
    """Mép cỏ uốn lượn từ x1 về x0 (để nối thành đa giác)."""
    pts = []
    k = phase
    for x in range(x1, x0 - 1, -step):
        pts.append((x, y + (amp if k % 2 else -amp) * (0.6 + 0.4 * ((k * 7) % 3) / 2)))
        k += 1
    if pts[-1][0] != x0:
        pts.append((x0, y))
    return pts


def bai_bien_1():
    m = Map('bai_bien_1', 'Bãi Biển Chính', 48, 32, 11)
    t = Terrain(m)
    t.land_poly([(0, 0), (48, 0), (48, 15), (45, 17), (40, 18), (35, 17), (31, 18), (28, 16), (24, 15),
                 (20, 16), (15, 14), (10, 15), (6, 13), (3, 14), (0, 13)])
    t.river([(29.5, -1), (30, 5), (32, 10), (31, 14), (30, 19)], 2.4)
    t.grass_poly([(0, 0), (48, 0)] + wave(0, 48, 8.6))
    t.pier_h(27, 35, 8)                       # cầu gỗ qua sông
    t.pier_v(7, 12, 25); t.pier_h(7, 26, 25)  # cầu tàu chữ L
    t.pier_h(12, 26, 22)                      # sàn gỗ cho tiệm cá
    t.pier_v(41, 16, 28); t.pier_h(37, 47, 28)
    t.finalize()
    m.stamp('fish_shop', 14, 15)
    m.portal(18, 0, 3, 1, 'loi_di_a', 'bottom'); m.portal(47, 7, 1, 3, 'bai_bien_2', 'west')
    m.spawn('top', 19, 1); m.spawn('east', 46, 8); m.spawn('dock', 8, 20)
    f = Forest(m, BEACH_TREES)
    f.clear(16, 0, 23, 9); f.clear(42, 5, 48, 12)
    f.band(0, 48, 0, 8)                       # gốc cây cách mép cỏ ít nhất 1 ô
    f.cluster(3, 10, 2, bushes=0)
    f.paint()
    return m


def bai_bien_2():
    m = Map('bai_bien_2', 'Vịnh Dừa', 40, 34, 22)
    t = Terrain(m)
    t.land_poly([(0, 0), (40, 0), (40, 22), (34, 23), (28, 21.5), (22, 23), (16, 22), (10, 23.5), (4, 22), (0, 23)])
    # hai bãi cỏ hai bên, mép cong mềm vào lối cát ở giữa
    t.grass_poly([(0, 0), (14, 0), (14.5, 3), (14, 6), (12.5, 8.5), (10, 10.5), (6, 11.5), (2, 11), (0, 11.5)])
    t.grass_poly([(26, 0), (40, 0), (40, 13), (37, 13.5), (33, 12.8), (29.5, 11.5), (27, 9), (25.8, 5.5), (25.6, 2)])
    t.pier_v(18, 19, 31)
    t.finalize()
    m.portal(0, 15, 1, 4, 'bai_bien_1', 'east')
    m.spawn('west', 1, 16); m.spawn('dock', 19, 25)
    f = Forest(m, BEACH_TREES)
    f.clear(0, 13, 4, 20); f.clear(16, 17, 23, 24)
    f.band(0, 12, 0, 9); f.band(29, 40, 0, 11); f.band(27, 31, 0, 8, bushes=False)
    f.cluster(5, 17, 2, bushes=0); f.cluster(35, 18, 2, bushes=0)
    f.paint()
    return m


def bai_bien_3():
    m = Map('bai_bien_3', 'Bến Thuyền', 48, 32, 33)
    t = Terrain(m)
    t.land_poly([(0, 0), (48, 0), (48, 19), (42, 20), (36, 19), (30, 21), (24, 20), (18, 21), (12, 19), (6, 20), (0, 18)])
    t.grass_poly([(0, 0), (48, 0)] + wave(0, 48, 9, amp=0.9, step=5))
    t.land_ellipse(8, 2.6, 3.6, 1.6, v=0)          # ao nước trong rừng
    t.pier_h(10, 45, 24)
    t.pier_v(12, 18, 24); t.pier_v(26, 19, 24); t.pier_v(40, 18, 24)
    t.finalize()
    m.stamp('shack', 15, 10)
    m.portal(18, 0, 3, 1, 'loi_di_b', 'bottom'); m.portal(47, 12, 1, 3, 'bai_bien_4', 'west')
    m.spawn('top', 19, 1); m.spawn('east', 46, 13); m.spawn('dock', 27, 25)
    f = Forest(m, BEACH_TREES)
    f.clear(16, 0, 23, 9); f.clear(42, 10, 48, 16); f.clear(13, 9, 22, 18)
    f.band(0, 48, 0, 8)
    f.cluster(4, 13, 3, bushes=0); f.cluster(44, 16, 2, bushes=0); f.cluster(33, 13, 2, bushes=0)
    f.paint()
    return m


def bai_bien_4():
    m = Map('bai_bien_4', 'Mỏm Đá', 40, 32, 44)
    t = Terrain(m)
    t.land_poly([(0, 0), (40, 0), (40, 12), (36, 14), (33, 13), (30, 16), (26, 15), (22, 18), (17, 17), (12, 19),
                 (7, 18), (3, 20), (0, 19)])
    t.land_poly([(21, 16), (26, 15), (28, 21), (25, 24), (22, 21)])      # mỏm cát nhô ra biển
    t.land_ellipse(32, 25, 3.6, 2.6)                                      # đảo nhỏ
    t.grass_ellipse(32, 24.6, 2.4, 1.6)
    t.grass_poly([(0, 0), (40, 0)] + wave(0, 40, 8.6, amp=0.8, step=4, phase=1))
    t.finalize()
    forced(m, [('palm_t', 30, 19), ('beach_palm', 33, 24)])
    m.portal(0, 8, 1, 4, 'bai_bien_3', 'east')
    m.spawn('west', 1, 9)
    f = Forest(m, BEACH_TREES)
    f.clear(0, 7, 5, 13)
    f.band(0, 40, 0, 8)
    f.cluster(8, 12, 2, bushes=0); f.cluster(35, 11, 2, bushes=0)
    f.paint()
    return m


def build_beaches(M):
    for f in (bai_bien_1, bai_bien_2, bai_bien_3, bai_bien_4):
        m = f(); M[m.id] = m
