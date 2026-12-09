from mapkit import *
from beaches import build_beaches
from walls import wall_village
from mapkit import COBBLE

def beach(id,name,seed,top_x=18):
  m=Map(id,name,40,26,seed); m.beach_base(16)
  m.portal(top_x,0,3,1,None,None); m.reserve(top_x-1,0,top_x+4,4)
  return m

def build():
  M={}
  build_beaches(M)   # 4 bãi biển: beaches.py
  # ---------- LÀNG: quảng trường + đài phun nước ở trung tâm
  m=Map('lang','Làng Chài',52,40,5)
  m.fill(0,0,52,40,GRASS)
  CX,CY=26,20                                   # tâm làng
  # nhà: (stamp, x, y, cột cửa so với mép trái)
  houses=[('clinic_store',19,3,11),('house_o',2,2,1),('house_b',36,1,3),('smithy',45,5,3),
          ('house_green',2,24,3),('house_g',12,26,3),('saloon',37,24,5)]
  # đường đất
  m.path([(51,20),(45,20),(39,19),(34,20)],3)                         # cổng đông -> quảng trường
  m.path([(18,20),(12,19),(6,20),(2,21)],3)                           # quảng trường -> phía tây
  m.path([(3,13),(9,14),(16,13),(22,14),(30,14),(37,13),(44,14),(49,15),(49,20)],2)   # ngõ phía bắc
  m.path([(2,36),(8,36),(14,37),(20,36),(26,37),(33,36),(41,35),(47,34),(49,28),(49,21)],3)  # ngõ phía nam
  m.path([(CX,27),(CX,36)],3)                                          # quảng trường -> ngõ nam
  for nm,x,y,door in houses:
    _,_,_,w,h,_=STAMPS[nm]; bx=x+door; by=y+h
    m.path([(bx,by),(bx,40)] if by>20 else [(bx,by),(bx,13)],2, stop_on_dirt=True)
  m.autotile()
  # quảng trường lát đá quanh đài phun nước (bo góc)
  for y in range(14,27):
    for x in range(18,35):
      dx,dy=abs(x-CX+0.5)/8.5,abs(y-CY)/6.5
      if dx*dx+dy*dy<=1.08: m.L['ground'][y][x]=m.r.choice(COBBLE)
  m.stamp('fountain',CX-2,CY-2)
  for nm,x,y,_ in houses: m.stamp(nm,x,y)
  # trang trí quanh quảng trường
  for nm,x,y in (('bench_w',21,18),('bench_w',30,18),('bench_w',21,23),('bench_w',30,23),
                 ('flowers',19,15),('flowers',31,15),('lamppost',20,24),('lamppost',32,24),
                 ('pot_plant',24,25),('pot_plant',28,25),('flower_bush',18,20),('flower_bush2',34,20)):
    m.place_near(nm,x,y)
  # trang trí quanh nhà
  deco=[('fence_wood',0,11),('picket',10,9),('planter',3,11),('pot_plant',11,7),('flower_bush',13,5),
        ('pots',31,10),('planter',27,12),('chair',34,9),('rock_s',43,10),('barrel_b',44,11),('flamingo',47,1),
        ('picket',0,33),('pot_plant',11,32),('flower_bush2',10,29),('fence_wood',22,30),('bench_w',35,32),
        ('flowers',45,29),('picket',30,30),('rock_m',33,28),('pot_plant',46,27),('trailer',41,36),('rug',14,35),
        ('lamppost',8,16),('lamppost',42,16),('lamppost',22,33),('lamppost',44,32)]
  for nm,x,y in deco: m.place_near(nm,x,y)
  m.stamp('cherry',11,2)   # cây khác do Forest trồng trong walls.py
  m.reserve(47,17,52,24); m.reserve(17,13,36,28)
  m.scatter(['bush2','flower_bush','flower_bush2','rock_s'],10,0,0,52,40)
  m.flowers(40)
  m.portal(51,19,1,3,'duong_noi','west')
  m.spawn('east',49,20); m.spawn('plaza',CX,CY+4)
  m=wall_village(m)          # tường: vách đá phía bắc + rừng dày quanh làng (walls.py)
  M[m.id]=m

  # ---------- ĐƯỜNG NỐI
  m=Map('duong_noi','Đường Ven Rừng',44,22,6)
  m.fill(0,0,44,22,GRASS)
  m.path([(0,10),(8,10),(15,11),(22,10),(30,11),(37,10)],3)
  m.path([(10,11),(9,16),(11,21)],3); m.path([(32,11),(33,16),(32,21)],3); m.path([(33,10),(33,8)],3)
  m.autotile()
  m.fill(27,1,41,7,POND,water=True); m.fill(27,7,41,8,PLANK)
  m.fill(32,4,35,7,PLANK); m.water[4][32]=m.water[4][33]=m.water[4][34]=False
  for y in range(4,7):
    for x in range(32,35): m.water[y][x]=False; m.block[y][x]=False
  m.stamp('fence_h',2,7); m.stamp('fence_h',14,7); m.stamp('fence_h',20,13)
  m.stamp('tent',2,14); m.stamp('campfire',6,16); m.stamp('cabin',14,1)
  for nm,x,y in (('logs',4,18),('signpost',13,13),('rock_s',20,16),('rock_m',24,18),('flower_bush',18,4),('flower_bush2',38,13),
                 ('bench_w',36,8),('pot_plant',13,5),('rock_s',42,15),('planter',15,6),('flower_bush',26,14)):
    m.place_near(nm,x,y)
  m.reserve(0,8,44,13); m.reserve(8,12,13,22); m.reserve(30,12,35,22); m.reserve(26,0,42,9)
  m.scatter(['pine','oak','oak2','bush','bush2','cherry'],14,0,0,44,22)
  m.flowers(25)
  m.portal(0,9,1,3,'lang','east'); m.portal(9,21,3,1,'loi_di_a','top'); m.portal(31,21,3,1,'loi_di_b','top')
  m.spawn('west',1,10); m.spawn('from_a',10,20); m.spawn('from_b',32,20); m.spawn('pond',33,6)
  M[m.id]=m

  # ---------- LỐI ĐI A (rừng → Bãi Biển Chính)
  m=Map('loi_di_a','Lối Rừng Thông',22,24,7)
  m.fill(0,0,22,24,GRASS)
  m.path([(10,0),(10,6),(8,11),(5,14),(5,23)],3); m.autotile()
  for nm,x,y in (('rock_m',13,8),('flower_bush',3,5),('rock_s',9,17),('logs',12,18),('flower_bush2',2,20)): m.place_near(nm,x,y)
  m.stamp('well_sign',13,3)
  m.scatter(['pine','pine','oak','oak2','bush','bush2'],16,0,0,22,24)
  m.flowers(15)
  m.portal(9,0,3,1,'duong_noi','from_a'); m.portal(4,23,3,1,'bai_bien_1','top')
  m.spawn('top',10,1); m.spawn('bottom',5,22)
  M[m.id]=m

  # ---------- LỐI ĐI B (đồng cỏ → Bến Thuyền)
  m=Map('loi_di_b','Lối Đồi Cát',22,24,8)
  m.fill(0,0,22,15,GRASS); m.fill(0,15,22,24,SAND)
  m.path([(10,0),(11,6),(15,10),(15,14)],3); m.autotile()
  for nm,x,y in (('picket',2,6),('flower_bush',6,3),('bench_w',17,6),('rock_s',5,11),('logs',3,20)): m.place_near(nm,x,y)
  m.reserve(13,14,18,24)
  m.stamp('palm_t',3,15); m.stamp('oak',17,12); m.stamp('beach_palm',8,20)
  m.scatter(['oak','oak2','bush','bush2','cherry'],8,0,0,22,13)
  m.flowers(12)
  m.portal(9,0,3,1,'duong_noi','from_b'); m.portal(14,23,3,1,'bai_bien_3','top')
  m.spawn('top',10,1); m.spawn('bottom',15,22)
  M[m.id]=m

  for m in M.values(): m.border(); m.tufts(m.w*m.h//40)
  return M
