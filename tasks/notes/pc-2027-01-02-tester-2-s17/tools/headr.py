import re,time
from PIL import Image
m=r.shared("pages"); g=r.g; w=r.shared("01_run_menus"); C=r.shared("02_clean_run"); sh=r.shared("run_report"); R3=r.shared("03_report"); S=r.shared("side_by_side")
def errs(k): return [l[:230] for l in r.said(k).splitlines() if ("[Error" in l or "Exception" in l) and "SteamAPI" not in l]
def sheet(out,ns,sz=(720,405)):
    s_=Image.new("RGB",((sz[0]+6)*2,(sz[1]+6)*((len(ns)+1)//2)),"white")
    for k,n in enumerate(ns): s_.paste(Image.open(r.folder/(n+".png")).convert("RGB").resize(sz,Image.LANCZOS),(k%2*(sz[0]+6),k//2*(sz[1]+6)))
    s_.save(str(r.folder/(out+".jpg")),quality=85); show(r.folder/(out+".jpg"))
