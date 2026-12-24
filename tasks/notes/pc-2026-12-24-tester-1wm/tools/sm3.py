"""gate 3's rest: smoke of a fire and blood behind an own live animal, one camera, paused: hidden / hiding stopped / hidden again"""
import sys,os; T_=r"C:/Users/user/AppData/Local/Temp/claude/s/157813887221/scratchpad/t/tools"; sys.path.insert(0,T_); os.chdir(T_)
from ga3 import *
N=r"C:/Users/user/AppData/Local/Temp/claude/s/845316217212/scratchpad"; PR="static:ForestOverlay.Game.BuildProbe "
def lb(): R(["call static:System.Reflection.Assembly LoadFrom %s/bl/out/Bl1.dll"%N,"set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear"])
def tiles(names,out,box=None):
    o=Image.new("RGB",(1500,281*len(names)))
    for i,row in enumerate(names):
        for j,n in enumerate(row): o.paste(Image.open(SH+"/"+n+".jpg").resize((500,281)),(j*500,i*281))
    o.save(N+"/t2/shots/"+out+".jpg",quality=88); print(out)
