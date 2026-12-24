"""T-1382 helpers"""
from wr2 import *
import glob,shutil
AT=os.path.join(os.path.dirname(q.DIR),"uploads","attempts"); CA="static:TheForest.Utils.LocalPlayer ActiveAreaInfo._currentCave"
UPL="Upload|Attempts|egister|Run '|attempt [0-9]+|SrcSend"
def mode(m): open(r"..\gw\mode.txt","w").write(m); print("gateway:",m or "on")
def ls(): 
    o=[os.path.relpath(f,AT) for f in glob.glob(AT+"/**",recursive=True) if os.path.isfile(f)]; print("uploads/attempts:",o); print("pending:",os.listdir(os.path.join(os.path.dirname(AT),"pending"))); return o
def pick(c="zz-ng"): R(["set BepInEx_Manager OverlayPlugin._host._modules[runmode]._pickedCfg.Value "+c])
def start(tag):
    p=os.path.getsize(q.LOG); front(); key("41",.4); print("started",waitlog(p,"attempt [0-9]+ started|NOT STARTED|refused",60)); time.sleep(1.5); key("11",.8); S(tag+"_go",w=640); return p
def finish(tag):
    p=os.path.getsize(q.LOG); R(["set "+CA+" NotInCaves","wait .6","set "+CA+" Cave02","wait 1"]); print("finished",waitlog(p,"finished|inish",8)); time.sleep(1.5); S(tag+"_fin",w=900); return p
def show(p,pat=UPL): print("\n".join(log(p,pat)))
