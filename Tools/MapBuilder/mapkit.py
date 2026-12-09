import random, json
from PIL import Image
from stamps import STAMPS, SKIP, CLEAN, ERASE
from composites import COMPOSITES, TREE_NAMES
OBJECTS=set(TREE_NAMES)|{'bush','bush2'}
import os
ROOT=os.path.dirname(os.path.abspath(__file__))
T=os.path.join(ROOT,"..","..","Assets","_Project","Art","Tilesets")+os.sep
BASE_SHEETS=['beach','outdoors','beach2','town']
SHEETS=BASE_SHEETS+['custom']   # custom = ô đã lọc bỏ vật thừa, sinh tự động
IMG={k:Image.open(T+k+'.png').convert('RGBA') for k in BASE_SHEETS}
CUSTOM_COLS=32; CUSTOM=[]; _custom_key={}
COLS={k:IMG[k].width//16 for k in BASE_SHEETS}; COLS['custom']=CUSTOM_COLS
def tid(sheet,x,y): return SHEETS.index(sheet)*10000+y*COLS[sheet]+x
def tile_img(t):
  s=SHEETS[t//10000]; i=t%10000
  if s=='custom': return CUSTOM[i]
  c=COLS[s]; x,y=i%c,i//c
  return IMG[s].crop((x*16,y*16,x*16+16,y*16+16))
_cache={}
def timg(t):
  if t not in _cache: _cache[t]=tile_img(t)
  return _cache[t]
def opaque(t): return timg(t).getbbox() is not None
def custom_tid(img):
  key=img.tobytes()
  if key not in _custom_key:
    _custom_key[key]=len(CUSTOM); CUSTOM.append(img)
  return 40000+_custom_key[key]
def save_custom(path):
  n=max(1,len(CUSTOM)); rows=(n+CUSTOM_COLS-1)//CUSTOM_COLS
  im=Image.new('RGBA',(CUSTOM_COLS*16,rows*16))
  for i,t in enumerate(CUSTOM): im.alpha_composite(t,((i%CUSTOM_COLS)*16,(i//CUSTOM_COLS)*16))
  im.save(path)
_clean={}
def cleaned(name,min_px=1500):
  # giữ các mảng pixel lớn (thân nhà), xoá vật nhỏ dính trong khung (thùng rác, biển, ghế...)
  if name in _clean: return _clean[name]
  if name in TREE_NAMES: min_px=1   # cây: giữ nguyên mọi chiếc lá
  from collections import deque
  sh,a,b,w,h,_=STAMPS[name]
  comp_img=COMPOSITES[name][0](IMG[COMPOSITES[name][1]]) if name in COMPOSITES else None
  im=comp_img if comp_img is not None else IMG[sh].crop((a*16,b*16,(a+w)*16,(b+h)*16))
  px=im.load(); W,H=im.size
  for e in ERASE.get(name,[]):
    x0,y0,x1,y1=e[:4]; keep_pal=None
    if len(e)>4:   # chỉ xoá pixel không thuộc bảng màu lấy mẫu (vd: màu mái)
      sx0,sy0,sx1,sy1=e[4]; keep_pal={px[xx,yy][:3] for yy in range(sy0,sy1) for xx in range(sx0,sx1)}
    for yy in range(y0,y1):
      for xx in range(x0,x1):
        if keep_pal is None or px[xx,yy][:3] not in keep_pal: px[xx,yy]=(0,0,0,0)
  seen=[[False]*W for _ in range(H)]; keep=Image.new('L',(W,H),0); kp=keep.load(); comps=[]
  for y in range(H):
    for x in range(W):
      if px[x,y][3]==0 or seen[y][x]: continue
      comp=[]; q=deque([(x,y)]); seen[y][x]=True
      while q:
        cx,cy=q.popleft(); comp.append((cx,cy))
        for dx in (-1,0,1):
          for dy in (-1,0,1):
            nx,ny=cx+dx,cy+dy
            if 0<=nx<W and 0<=ny<H and not seen[ny][nx] and px[nx,ny][3]>0: seen[ny][nx]=True; q.append((nx,ny))
      comps.append(comp)
  big=max(len(c) for c in comps)
  for comp in comps:
      if len(comp)>=min(min_px,big):
        for cx,cy in comp: kp[cx,cy]=255
  out=Image.new('RGBA',(W,H)); out.paste(im,(0,0),keep)
  ids={}
  for dy in range(h):
    for dx in range(w):
      t=out.crop((dx*16,dy*16,dx*16+16,dy*16+16))
      if t.getbbox() is None: continue
      orig=tid(sh,a+dx,b+dy)
      ids[(dx,dy)]=orig if comp_img is None and t.tobytes()==timg(orig).tobytes() else custom_tid(t)
  _clean[name]=ids; return ids

# ---- ground palettes
SAND=[tid('beach2',5,1)]*10+[tid('beach2',4,1),tid('beach2',6,1)]   # ô cát trơn, không có mảng tối
SEA=[tid('beach',7,6)]
SHORE=tid('beach',5,8)
GRASS=[tid('outdoors',1,13)]*14+[tid('outdoors',1,16)]
TUFT=tid('outdoors',4,12)

DIRT=[tid('outdoors',1,9)]*6+[tid('outdoors',2,9),tid('outdoors',1,7)]
# ô chuyển tiếp: ô đất có cỏ ở cạnh/góc tương ứng
O=lambda x,y: tid('outdoors',x,y)
EDGE={'N':[O(1,8),O(1,8),O(5,8)],'S':[O(1,10)],'W':[O(0,9)],'E':[O(3,9)],
      'NW':[O(0,8)],'NE':[O(3,8)],'SW':[O(0,10)],'SE':[O(3,10)],
      'iNE':[O(2,7)],'iNW':[O(2,8)],'iSE':[O(3,7)],'iSW':[O(2,10)]}
FLOWERS=[O(1,6),O(2,6)]
COBBLE=[tid('town',0,23),tid('town',1,23),tid('town',0,24),tid('town',1,24),tid('town',31,31)]
PLANK=[tid('town',4,30)]
POND=[tid('outdoors',10,13)]

LAYERS=['ground','ground2','decor','front']
class Map:
  def __init__(s,id,name,w,h,seed=1):
    s.id,s.name,s.w,s.h=id,name,w,h; s.r=random.Random(seed)
    s.L={l:[[-1]*w for _ in range(h)] for l in LAYERS}
    s.block=[[False]*w for _ in range(h)]; s.water=[[False]*w for _ in range(h)]
    s.portals=[]; s.spawns={}
    s.objects=[]; s.objcells=set()   # cây/bụi là object riêng (prefab trong Unity)
  def inb(s,x,y): return 0<=x<s.w and 0<=y<s.h
  def fill(s,x0,y0,x1,y1,pal,layer='ground',water=False):
    for y in range(max(0,y0),min(s.h,y1)):
      for x in range(max(0,x0),min(s.w,x1)):
        s.L[layer][y][x]=s.r.choice(pal)
        s.water[y][x]=water; s.block[y][x]=water
  def add_obj(s,name,x,y,trunks=None):
    _,_,_,w,h,solid=STAMPS[name]
    s.objects.append(dict(prefab=name,x=x,y=y,w=w,h=h))
    for Y in range(y,y+h):
      for X in range(x,x+w): s.objcells.add((X,Y))
    if trunks is None:
      trunks=[(x+w//2,y+h-1)] if name in TREE_NAMES else [(X,y+h-1) for X in range(x,x+w)]
    for X,Y in trunks:
      if s.inb(X,Y): s.block[Y][X]=True
  def stamp(s,name,x,y,walk=None):
    if name in OBJECTS: s.add_obj(name,x,y); return
    sh,a,b,w,h,solid=STAMPS[name]; skip=SKIP.get(name,[])
    cl=cleaned(name) if (name in CLEAN or name in TREE_NAMES) else None
    for dy in range(h):
      for dx in range(w):
        if cl is None and (dx,dy) in skip: continue
        X,Y=x+dx,y+dy
        if not s.inb(X,Y): continue
        if cl is not None:
          if (dx,dy) not in cl: continue
          t=cl[(dx,dy)]
        else:
          t=tid(sh,a+dx,b+dy)
          if not opaque(t): continue
        if solid==0:
          s.L['decor'][Y][X]=t; s.block[Y][X]=False; s.water[Y][X]=False   # walkable (dock, plaza...)
        elif dy>=h-solid:
          s.L['decor'][Y][X]=t; s.block[Y][X]=(name not in TREE_NAMES or dx==w//2)   # cây: chỉ chặn ô thân
        else:
          s.L['front'][Y][X]=t
  def scatter(s,names,n,x0,y0,x1,y1,tries=400):
    placed=0
    for _ in range(tries):
      if placed>=n: break
      nm=s.r.choice(names); _,_,_,w,h,_=STAMPS[nm]
      x=s.r.randrange(x0,max(x0+1,x1-w)); y=s.r.randrange(y0,max(y0+1,y1-h))
      if s.free(x,y,w,h): s.stamp(nm,x,y); placed+=1
  def free(s,x,y,w,h):
    for Y in range(y,y+h):
      for X in range(x,x+w):
        if not s.inb(X,Y) or s.L['ground'][Y][X] not in NATURAL or s.block[Y][X] or s.water[Y][X] or s.L['decor'][Y][X]!=-1 or s.L['front'][Y][X]!=-1 or (X,Y) in s.objcells or s.reserved(X,Y): return False
    return True
  _res=None
  def reserve(s,x0,y0,x1,y1):
    s._res=(s._res or [])+[(x0,y0,x1,y1)]
  def reserved(s,x,y): return any(a<=x<c and b<=y<d for a,b,c,d in (s._res or []))
  def beach_base(s,shore):
    s.fill(0,0,s.w,shore,SAND)
    s.fill(0,shore,s.w,s.h,SEA,water=True)
    for x in range(s.w): s.L['ground2'][shore][x]=SHORE
  def tufts(s,n):
    for _ in range(n):
      x,y=s.r.randrange(s.w),s.r.randrange(s.h)
      if s.L['ground'][y][x] in GRASS and s.L['decor'][y][x]==-1 and s.L['front'][y][x]==-1: s.L['ground2'][y][x]=TUFT
  def path(s,pts,width=3,pal=None,stop_on_dirt=False):
    pal=pal or DIRT; r0=-(width//2); r1=r0+width; D=set(DIRT)
    for (x0,y0),(x1,y1) in zip(pts,pts[1:]):
      n=max(abs(x1-x0),abs(y1-y0),1)
      for i in range(n+1):
        cx=round(x0+(x1-x0)*i/n); cy=round(y0+(y1-y0)*i/n)
        if stop_on_dirt and i>1 and s.inb(cx,cy) and s.L['ground'][cy][cx] in D: return
        for dy in range(r0,r1):
          for dx in range(r0,r1):
            X,Y=cx+dx,cy+dy
            if s.inb(X,Y) and not s.water[Y][X]: s.L['ground'][Y][X]=s.r.choice(pal)
  def autotile(s):
    D=set(DIRT); G=set(GRASS)
    g=lambda x,y: s.inb(x,y) and s.L['ground'][y][x] in G
    new={}
    for y in range(s.h):
      for x in range(s.w):
        if s.L['ground'][y][x] not in D: continue
        n,e,so,w=g(x,y-1),g(x+1,y),g(x,y+1),g(x-1,y)
        key=None
        if n and w: key='NW'
        elif n and e: key='NE'
        elif so and w: key='SW'
        elif so and e: key='SE'
        elif n: key='N'
        elif so: key='S'
        elif w: key='W'
        elif e: key='E'
        elif g(x+1,y-1): key='iNE'
        elif g(x-1,y-1): key='iNW'
        elif g(x+1,y+1): key='iSE'
        elif g(x-1,y+1): key='iSW'
        if key: new[(x,y)]=s.r.choice(EDGE[key])
    for (x,y),t in new.items(): s.L['ground'][y][x]=t
  def place_near(s,nm,x,y,rad=2):
    _,_,_,w,h,solid=STAMPS[nm]
    for d in range(rad+1):
      for dy in range(-d,d+1):
        for dx in range(-d,d+1):
          if max(abs(dx),abs(dy))==d and s.free(x+dx,y+dy,w,h):
            s.stamp(nm,x+dx,y+dy); return True
    return False
  def flowers(s,n):
    for _ in range(n):
      x,y=s.r.randrange(s.w),s.r.randrange(s.h)
      if s.L['ground'][y][x] in GRASS and s.L['ground2'][y][x]==-1 and s.L['decor'][y][x]==-1 and s.L['front'][y][x]==-1:
        s.L['ground'][y][x]=s.r.choice(FLOWERS)
  def portal(s,x,y,w,h,target,spawn): s.portals.append(dict(x=x,y=y,w=w,h=h,target=target,spawn=spawn))
  def spawn(s,name,x,y): s.spawns[name]=dict(x=x,y=y)
  def border(s):
    # block outer edge except portal cells
    for x in range(s.w):
      for y in (0,s.h-1): s.edge(x,y)
    for y in range(s.h):
      for x in (0,s.w-1): s.edge(x,y)
  def edge(s,x,y):
    if any(p['x']<=x<p['x']+p['w'] and p['y']<=y<p['y']+p['h'] for p in s.portals): return
    s.block[y][x]=True
  def render(s,scale=1):
    im=Image.new('RGBA',(s.w*16,s.h*16),(0,0,0,255))
    from forest import stamp_image
    for l in LAYERS:
      if l=='front':   # cây/bụi vẽ theo thứ tự gốc (giống y-sort trong Unity), trước lớp mái nhà
        for ob in sorted(s.objects,key=lambda o:(o['y']+o['h'],o['x'])):
          im.alpha_composite(stamp_image(ob['prefab']),(ob['x']*16,ob['y']*16))
      for y in range(s.h):
        for x in range(s.w):
          t=s.L[l][y][x]
          if t>=0: im.alpha_composite(timg(t),(x*16,y*16))
    return im
  def export(s):
    flat=lambda g:[v for row in g for v in row]
    return dict(id=s.id,name=s.name,width=s.w,height=s.h,tileSize=16,sheets=SHEETS,sheetColumns=[COLS[k] for k in SHEETS],
      layers=[dict(name=l,tiles=flat(s.L[l])) for l in LAYERS],
      collision=[1 if v else 0 for v in flat(s.block)], water=[1 if v else 0 for v in flat(s.water)],
      portals=s.portals, spawns=[dict(name=k,**v) for k,v in s.spawns.items()], objects=s.objects)

NATURAL=set(GRASS+SAND+COBBLE+FLOWERS)
