"""door506.py: T-2330 1 to 3 at the Cave 5 door"""
from h import *
import glob,hashlib
PM="BepInEx_Manager OverlayPlugin._host._modules[practice]"; CL="BepInEx_Manager OverlayPlugin._host._modules[commandline]"; D=os.path.dirname(q.DIR); p0=os.path.getsize(q.LOG); DX,DY,DZ=598.94,69.11,940.89
def files(): return {f:hashlib.md5(open(f,"rb").read()).hexdigest()[:8] for f in glob.glob(D+"/segments/**",recursive=True)+glob.glob(D+"/savestates/**",recursive=True) if os.path.isfile(f)}
def diff(a,b): return [os.path.basename(f) for f in sorted(set(a)|set(b)) if a.get(f)!=b.get(f)]
def caves(): return re.findall(r"in caves (\w+)",R(["player"]))
def todoor(): R(["tab close","tp %s %s %s 104"%(DX,DY,DZ),"wait 4","axis Vertical 1 2.5","wait 2.8"])
def letgo(p,sec=15):
    t0=time.time()
    while time.time()-t0<sec:
        if log(p,"let go"): return True
        time.sleep(.1)
    return False
if __name__=="__main__":
    open(D+"/segments/zz506d.txt","w").write("[segment]\nid       = zz506door\nname     = zzdoor\ncategory = e2e\nspawn    = %s %s %s 104.00 0.00\nstart    = zone %s %s %s 3.00\nend      = zone %s 160 %s 3.00\nsplit    = Finish\n"%(DX,DY,DZ,DX,DY,DZ,DX,DZ))
    R(["set static:Cheats GodMode true","set static:Cheats NoEnemies true","set static:TheForestAtmosphere Instance.TimeOfDay 20","call %s.Reload"%PM,"wait .5","select zz506door"]); todoor(); S("d0",w=700); print("at",P(),caves()); a=files(); p=os.path.getsize(q.LOG)
    t=R(["press Take","wait .6","capture zz506a","wait .3","call %s.QuickSaveSpot"%PM,"wait .4","shot d1","call %s.Execute \"savespot zzwalk\" true"%CL,"wait .4","shot d2","call %s.Execute \"starthere zzdoor\" true"%CL,"wait .4","call %s.CaptureStartState %s._selected"%(PM,PM),"wait .3","capture zz506b","wait 2.2","capture zz506c"],90)
    print(re.sub(r"(?m)^(>|< #|__).*\n?","",t)[-1500:]); print("let go",letgo(p),P(),caves()); b=files(); print("FILES CHANGED IN THE WALK",diff(a,b)); 
    print("\n".join(log(p,"ommand line|aptur|SPOT|MoveWatch|xception|not saved|Not saved")))
    p=os.path.getsize(q.LOG); R(["wait .5","capture zz506d","waitidle 40","call %s.QuickSaveSpot"%PM,"wait .5"],90); S("d3",w=700); print("AFTER",diff(b,files()))
    R(["tp %s %s %s 104"%(DX,DY,DZ),"wait 2"]); print("surface",P(),caves()); R(["restore zz506d","waitidle 60","wait 2.5"],90); print("restored",P(),caves()); S("d4",w=700); y=P(); R(["wait 1.5"]); print("still",P())
    R(["tp %s %s %s 104"%(DX,DY,DZ),"wait 3"]); print("out",P(),caves()); S("d5",w=700)
    print("trigger flags",re.findall(r" = (.*)",R(["get %s AnimControl.playerCollider.isTrigger"%LP,"get %s AnimControl.playerHeadCollider.isTrigger"%LP]))); print("\n".join(log(p,"aptur|SPOT|xception|let go|estor")[-12:]))
