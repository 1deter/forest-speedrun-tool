import sys,os; sys.path.insert(0,"../mp"); from br import *
from PIL import Image
SH="../t/shots/"; HELD="call BepInEx_Manager OverlayPlugin._host._modules[savestates]._bridge.HeldIds"
CAVES="get static:TheForest.Utils.LocalPlayer IsInCaves"
PAT=r"xception|MoveWatch|clean-up|Savestate|runner back|keep loaded|Restart|rror|falling"
def pic(n,w=900):
    f=os.path.join(DIR,n+".png")
    for _ in range(50):
        try: im=Image.open(f); im.load(); break
        except Exception: time.sleep(.1)
    im=im.convert("RGB"); im=im.resize((w,im.height*w//im.width)); im.save(SH+n+".jpg",quality=80)
def sheet(ns,o,c=3,w=640):
    ims=[]
    for n in ns: pic(n,w); ims.append(Image.open(SH+n+".jpg"))
    h=ims[0].height; r=(len(ims)+c-1)//c; s=Image.new("RGB",(w*c,h*r))
    for i,m in enumerate(ims): s.paste(m,(i%c*w,i//c*h))
    s.save(SH+o+".jpg",quality=80)
def pl(t): return " ".join("(%s)%s/%s"%(a.replace(" ",""),b[0],s) for a,b,s in re.findall(r"'player' at \(([^)]*)\)[^\n]*\n\s*in caves (\w+), speed ([\d.]+)",t))
def lg(p,pat=PAT,n=200):
    time.sleep(2.1)
    for l in log_since(p,pat):
        if "Bridge #" not in l: print("   ",re.sub(r"^\[\w+\s*:\s*\w+\] ","",l)[:n])
    sys.stdout.flush()
IN=["tp 598.94 69.11 940.89 104","wait 4","axis Vertical 1 2.5","wait 2.7"]
def raw(t): return [re.sub(r"'player' at|velocity ","",b) for b in (" ".join(b.split())[:150] for b in re.findall(r"'player' at .*?(?=< #)",t,re.S))]
def held(t): return [re.findall(r"\] (\d+)",b.split("< #")[0]) for b in t.split("HeldIds() returned")[1:]]
import shutil,glob
F=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay"
PR="BepInEx_Manager OverlayPlugin._host._modules[practice]"; RM="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"
CL=lambda s:'call BepInEx_Manager OverlayPlugin._host._modules[commandline].Execute "%s" false'%s
def spot(i,name,sp,box,end,state=None,extra=""):
    if state: shutil.copy(F+r"\savestates\%s.fosave"%state,F+r"\savestates\segments\%s.fosave"%i)
    open(F+r"\segments\zz-%s.txt"%i,"w").write("[segment]\nid       = %s\nname     = %s\ncategory = Segments\nspawn    = %s\nstart    = box %s\nend      = box %s\n%s"%(i,name,sp,box,end,extra))
def reload(): return bridge(["call %s.Reload"%PR])
