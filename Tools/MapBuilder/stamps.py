# name: (sheet, x, y, w, h, solid_rows_from_bottom)  -> solid footprint rows used for collision
STAMPS={
 # beach.png
 'shack':      ('beach',0,12,5,7,3),
 'boat':       ('beach',5,17,3,2,2),
 'dock_v':     ('beach',8,16,3,4,0),
 'dock_v_mid': ('beach',8,16,3,3,0),
 'dock_top':   ('beach',11,26,4,4,0),
 'dock_end':   ('beach',11,27,4,4,0),
 'fish_shop':  ('beach',0,21,10,10,4),
 'dock_long':  ('beach',11,26,4,5,0),
 'lamp':       ('beach',11,21,1,1,1),
 'lamp2':      ('beach',12,21,1,1,1),
 'bench':      ('beach',13,21,2,1,1),
 'signpost':   ('beach',10,21,1,3,1),
 'rope':       ('beach',11,16,1,1,1),
 'crate':      ('beach',7,19,1,1,1),
 'barrel_b':   ('beach',15,26,1,2,1),
 'beach_palm': ('beach',13,8,2,2,1),
 'boulder':    ('beach',12,10,3,3,2),
 'sea_rock':   ('beach',12,13,3,3,2),
 'logs':       ('beach',0,6,5,2,1),
 'driftwood':  ('beach',0,8,3,3,0),
 'tidepool':   ('beach',9,3,3,4,4),
 'rock_patch': ('beach',4,2,3,3,0),
 'campfire':   ('beach',3,10,1,1,1),
 'table':      ('beach',11,17,3,2,1),
 # beach2.png
 'palm_s':     ('beach2',1,5,3,5,1),
 'palm_t':    ('town',0,0,3,6,1),   # ảnh: src/trees.png
 'palm_l':     ('beach2',17,13,4,5,1),
 'palm_r':     ('beach2',21,13,4,5,1),
 'bush_trop':  ('beach2',0,13,5,4,2),
 'starfish':   ('beach2',12,9,1,1,0),
 # outdoors.png
 'oak':       ('town',0,0,3,6,1),   # ảnh: src/trees.png
 'oak2':      ('town',0,0,3,6,1),   # ảnh: src/trees.png
 'pine':      ('town',0,0,3,6,1),   # ảnh: src/trees.png
 'oak_big':   ('town',0,0,3,6,1),   # ảnh: src/trees.png
 'maple_t':    ('town',0,0,3,6,1),   # ảnh: src/trees.png
 'leafy_y':    ('town',0,0,3,6,1),   # ảnh: src/trees.png
 'jungle':     ('town',0,0,3,6,1),   # ảnh: src/trees.png
 'jungle2':    ('town',0,0,3,6,1),   # ảnh: src/trees.png
 'palm_s':     ('town',0,0,3,6,1),   # ảnh: src/trees.png
 'palm_t2':    ('town',0,0,3,6,1),   # ảnh: src/trees.png
 'cherry':     ('outdoors',16,0,5,6,1),
 'fence_h':    ('outdoors',8,14,4,2,1),
 'tent':       ('outdoors',14,6,3,4,2),
 'well_sign':  ('outdoors',11,17,1,2,1),
 'busstop':    ('outdoors',0,37,8,6,3),
 'cabin':      ('outdoors',4,32,5,5,3),
 'blue_house': ('outdoors',11,26,11,11,4),
 'tower':      ('outdoors',0,25,4,12,4),
 # town.png
 'house_o':    ('town',0,0,8,9,3),
 'house_b':    ('town',8,0,8,11,3),
 'house_g':    ('town',16,1,9,10,3),
 'clinic':     ('town',0,11,5,8,3),
 'clinic_store':('town',0,9,15,11,3),   # ảnh ghép trong composites.py
 'store':      ('town',5,11,10,9,3),
 'saloon':     ('town',15,11,7,9,3),
 'house_green':('town',5,20,9,9,3),
 'trailer':    ('town',14,20,8,4,2),
 'town_tree': ('town',0,0,3,6,1),   # ảnh: src/trees.png
 'bush':       ('town',18,24,3,3,1),
 'bush2':      ('town',18,27,2,2,1),
 'fountain':   ('town',16,32,5,5,4),
 'plaza':      ('town',26,26,6,6,0),
 'flowers':    ('town',23,29,3,3,1),
 'planter':    ('town',4,9,3,1,1),
 'bench_w':    ('town',2,9,2,2,1),
 'pot_plant':  ('town',1,9,1,1,1),
 'fence_wood': ('town',0,25,3,2,1),
 'picket':     ('town',0,28,3,2,1),
 'lamppost':   ('town',11,28,1,4,1),
 'rug':        ('town',1,31,2,1,0),
 'flamingo':   ('town',10,33,2,2,1),
 'chair':      ('town',22,1,1,2,1),
 'pots':       ('town',23,2,2,1,1),
 'smithy':     ('town',25,0,5,8,3),
 'rock_s':     ('outdoors',7,9,1,1,1),
 'rock_m':     ('outdoors',7,11,1,1,1),
 'flower_bush':('outdoors',7,10,1,1,1),
 'flower_bush2':('outdoors',7,12,1,1,1),
}

SKIP={
 'cherry':[(0,5),(4,5)],
 'clinic':[(0,0),(0,1)],
 'house_green':[(0,0),(1,0),(8,0),(6,8),(7,8),(8,8)],


 'house_b':[(0,0),(1,0),(4,0),(5,0),(6,0),(7,0),(0,1),(1,1),(5,1),(6,1),(7,1),(0,2),(1,2),(6,2),(7,2),(7,3)],
 'house_g':[(0,0),(1,0),(6,0),(7,0),(8,0),(6,1),(7,1),(8,1)],
 'clinic_store':[(0,0),(0,1)],
}

# lọc vật thừa theo pixel (thay cho SKIP)
CLEAN={'cherry','house_b','house_g','house_o','clinic_store','saloon','smithy','house_green'}
# vùng pixel (trong khung stamp) xoá trước khi lọc
ERASE={'cherry':[(62,58,80,96,(10,8,70,50))],'house_b':[(56,0,128,56,(10,40,110,110))],'house_green':[(96,128,144,144)]}

# kích thước stamp của cây lấy theo ảnh thật trong src/trees.png
from composites import TREE_NAMES as _TN, tree_size as _ts
for _n in _TN:
    _w, _h = _ts(_n)
    STAMPS[_n] = ('town', 0, 0, _w, _h, 1)
