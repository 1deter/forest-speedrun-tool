"""br.py run: a run on t28 flat with a wall, a log cabin (medium) and a table put up, the cabin hit; run pictures and lists at 6 moments -> ../../br"""
from h import *; import json
BO=r"C:/Users/user/AppData/Local/Temp/claude/s/659789936367/scratchpad/br/"
PR="static:ForestOverlay.Game.BuildProbe "; RM="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"; CK="get %s._timer.Run.Recorder.Elapsed"%RM
SP="s-28a000000008"; PL={"WallEx":(641,-681),"Cross":(650,-677),"Table":(658,-681)}; CX,CZ=650,-680
LOOK_AT=["call "+PR+"Stand 650 -690 0"]
def one(stage): return LOOK_AT+["wait 1.1","call "+PR+"Drawn %s %s 16 %srun.%s.txt"%(CX,CZ,BO,stage),CK,"wait .1","shot br_run_%s"%stage]
if __name__=="__main__":
    for f in os.listdir(BO): os.remove(BO+f)
    p=os.path.getsize(q.LOG); T={}
    print(R(["set static:Cheats GodMode true","tab close","select "+SP,"restart "+SP,"waitidle 20","wait 1.5","axis Vertical 1 .35","wait .6","get %s._timer.Status"%RM],60)[-160:])
    def go(stage,extra):
        t=R(extra+one(stage),90); T[stage]=float(re.findall(r"Recorder\.Elapsed = ([\d.]+)",t)[-1])
        print(stage,T[stage],[l[:120] for l in t.splitlines() if "returned" in l and "Drawn" not in l and "Stand" not in l],[l for l in t.splitlines() if "error" in l][:3])
    go("before",[])
    for k,(x,z) in PL.items():
        go("bp_"+k,["call "+PR+"Stand %s %s 0"%(x,z-4),"call "+PR+"Make "+k,"wait .5","call "+PR+"Aim %s %s 3"%(x,z),"wait .2","call "+PR+"Place"])
        go("up_"+k,["call "+PR+"Build %s %s 6"%(x,z),"wait .5"])
    go("hit",["call "+PR+"Stand 641 -683 0","wait .3","call "+PR+"Use 641 -681 6 %suse.txt"%BO])
    go("hit2",["call "+PR+"Use 641 -681 6 %suse2.txt"%BO,"wait .3","call "+PR+"Use 641 -681 6 %suse3.txt"%BO])
    go("end",["wait 1.5"])
    R(["tp 650 95.3 -664 0","wait 1.5"]); print("\n".join(log(p,"Run '|finished|Replay build|rror|xception|Run memory")))
    json.dump(T,open(BO+"T.json","w")); print(open(BO+"use.txt").read(),open(BO+"use2.txt").read())
