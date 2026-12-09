"""Dựng lại toàn bộ map: python build_maps.py
- Sửa bố cục trong maps.py, khung stamp trong stamps.py
- Xuất JSON vào Assets/_Project/Data/Maps và ảnh xem trước vào MapPreviews"""
import os, json
from PIL import Image, ImageDraw
from mapkit import ROOT, save_custom
from maps import build

DATA=os.path.join(ROOT,"..","..","Assets","_Project","Data","Maps")
PREV=os.path.join(ROOT,"..","..","MapPreviews")
os.makedirs(DATA,exist_ok=True); os.makedirs(PREV,exist_ok=True)
M=build()
imgs={}
save_custom(os.path.join(ROOT,'..','..','Assets','_Project','Art','Tilesets','custom.png'))
# ảnh cây/bụi cho prefab trong Unity (pivot ở đáy giữa)
from forest import stamp_image
OBJ=os.path.join(ROOT,'..','..','Assets','_Project','Art','Sprites','World')
os.makedirs(OBJ,exist_ok=True)
for name in sorted({o['prefab'] for m in M.values() for o in m.objects}):
    stamp_image(name).save(os.path.join(OBJ,name+'.png'))
for k,m in M.items():
    with open(os.path.join(DATA,k+".json"),"w",encoding="utf-8") as f:
        json.dump(m.export(),f,ensure_ascii=False)
    im=m.render(); im.save(os.path.join(PREV,k+".png")); imgs[k]=im

# ảnh tổng quan: hàng 1 làng + đường nối + 2 lối đi, hàng 2-3 bốn bãi biển
rows=[["lang","duong_noi","loi_di_a","loi_di_b"],["bai_bien_1","bai_bien_2"],["bai_bien_3","bai_bien_4"]]
sc=0.5; pad=12; lab=22
def sz(k): return max(int(imgs[k].width*sc),len(M[k].name+k)*8+60),int(imgs[k].height*sc)
W=max(sum(sz(k)[0]+pad for k in r) for r in rows)+pad
H=sum(max(sz(k)[1] for k in r)+lab+pad for r in rows)+pad
o=Image.new("RGBA",(W,H),(30,34,40,255)); d=ImageDraw.Draw(o); y=pad
from PIL import ImageFont
try: font=ImageFont.truetype("arial.ttf",14)
except OSError: font=None
for r in rows:
    x=pad
    for k in r:
        w,h=sz(k); d.text((x,y+4),f"{M[k].name}  ({k}, {M[k].w}x{M[k].h})",fill=(255,230,120,255),font=font)
        o.alpha_composite(imgs[k].resize((w,h),Image.NEAREST),(x,y+lab)); x+=w+pad
    y+=max(sz(k)[1] for k in r)+lab+pad
o.save(os.path.join(PREV,"_tong_quan.png"))
print("Built:",", ".join(M))
