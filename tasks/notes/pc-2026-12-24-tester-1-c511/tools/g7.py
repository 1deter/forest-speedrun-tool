from g1 import *
RA="static:ForestOverlay.Game.ReplayAnimals"; N="C:/Users/user/AppData/Local/Temp/claude/s/730468861008/scratchpad"
Z=lambda c:R([c]).split("returned")[-1].split("\n")[0].strip()[:600]
def load_all():
    for l in("An6","An8","A12"): lp(l)
    R(["call static:System.Reflection.Assembly LoadFrom %s/fl/out/Fl1.dll"%N,"set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear"])
def get(n): Z("call static:Fl1 Get %s/live/%s.txt"%(N,n)); t=open("%s/live/%s.txt"%(N,n)).read(); print("--",n); print(t[:2600]); return t
def watch(): R(["call %s.ToggleReplayCamera"%PM,"wait .6"])
def grid(names,out,cols=3):
    w,h=560,315; o=Image.new("RGB",(w*cols,h*((len(names)+cols-1)//cols)))
    for i,n in enumerate(names): o.paste(Image.open(SH+"/"+n+".jpg").resize((w,h)),(i%cols*w,i//cols*h))
    o.save(SH+"/"+out+".jpg",quality=88); print("sheet",SH+"/"+out+".jpg")
