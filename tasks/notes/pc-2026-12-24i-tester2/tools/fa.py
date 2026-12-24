"""fa.py probe|rec : run A, fires on creatures"""
import sys; MODE=sys.argv[1]; sys.argv[1]="none"
from ba import *
import math
OUT=lib.Path("C:/ForestCopies/t61/burn"); PX,PY,PZ=650,95.1,-693; ID="e2e-burnA"
def q(l): return said(R_(F+l)[0])
def face(n,back=None):
    w=q("Where "+n)
    if "at " not in w: return None
    x,y,z=[float(v) for v in w.split("at ")[1].split()[:3]]; yaw=math.degrees(math.atan2(x-PX,z-PZ)); R_("tp %.2f %.2f %.2f %.1f"%(PX,PY,PZ,yaw)); return (round(x-PX,1),round(z-PZ,1))
CL="call %s %s._timer.get_Status"%(P,M)
def clock(): return q("Clock")
shotn=[]
def snap(n): 
    v=q("Clock"); R_("shot fa_"+n); shotn.append([n,float(v.split()[-1])]); return v
def cheats(): R_("set static:Cheats GodMode true","set static:Cheats Creative true","set static:Cheats InfiniteEnergy true","set static:Cheats NoEnemies false","tab close")
if MODE=="probe":
    fdll(); cheats(); R_("tp %f %f %f 0"%(PX,PY,PZ)); print(q("Enemy x amount_bogus=1 650 -680"))
def spawn(n,kind,x,z,hp):
    R_(F+"Enemy %s %s=1 %s %s"%(n,kind,x,z),"wait 1.3")
    for _ in range(12):
        v=q("Hp %s %d"%(n,hp))
        if "FAIL" not in v: return True
        time.sleep(.25)
    print("   ! no",n,v); return False
def begin(ID,yaw=0):
    a,b,c=PX,PY,PZ
    e2e.segments(t,"[segment]\nid       = %s\nname     = %s\ncategory = e2e\nspawn    = %.2f %.2f %.2f 0.00 0.00\nstart    = zone %.2f %.2f %.2f 3.00\nend      = zone %.2f %.2f %.2f 3.00\nsplit    = Finish"%(ID,ID.replace("-"," "),a,b,c,a,b+40,c,a,b+90,c))
    R_("tab close","select "+ID,"restart "+ID,timeout=60); m=t.log.mark(); R_("wait .5","tp %.2f %.2f %.2f 0"%(a,b+40,c),"wait .5","tp %.2f %.2f %.2f %d"%(a,b,c,yaw),"wait .4"); print("run",G.get(P,M+"._timer.Status")); return m
def finish(m): R_("tp %.2f %.2f %.2f 0"%(PX,PY+90,PZ),"wait .5"); print("finished",t.log.wait(r"finished in (\S+)",m,20,"finish").group(1)); R_("tp %.2f %.2f %.2f 0"%(PX,PY,PZ))
def logs2(L):
    for l in L():
        l=l.split("]",1)[-1].strip()
        if "Bridge #" not in l and re.search("xception|Replay (actors|bodies)|burning",l): print("  LOG",l[:240])
if MODE=="rec2":
    ID="e2e-burnB"; L=Tail(); e2e.to_title(t); e2e.load_slot(t,5); fdll(); cheats(); m=begin(ID); T0=time.time(); print(said(R_("call static:ForestOverlay.Game.SoundProbe Begin")[0])[:30]); q("Rec %s/run2.txt 0.1"%OUT.as_posix())
    spawn("b","amount_male",648,-682,100000); print("b",face("b"),q("Douse b"),q("Burn b")[-12:]); time.sleep(1.5); face("b"); snap("b1"); q("Hp b 1"); print("kill b",q("Kill b")[-12:])
    spawn("c","amount_male",653,-684,100000); print("c",face("c"),q("Burn c")[-12:]); tc=time.time(); face("b"); snap("b2")
    while time.time()-tc<5: time.sleep(.1)
    print("c again",q("Douse c"),q("Burn c")[-12:]); time.sleep(1); face("c"); snap("c1"); q("Hp c 1"); print("kill c",q("Kill c")[-12:]); time.sleep(1); snap("c2")
    time.sleep(3); face("c"); snap("c3"); spawn("v","amount_armsy",650,-681,100000); print("v",face("v"),q("Douse v"),q("Burn v")[-12:]); time.sleep(1.5); face("v"); snap("v1"); q("Hp v 1"); print("kill v",q("Kill v")[-12:]); time.sleep(4); snap("v2"); time.sleep(5); snap("v3"); time.sleep(9); snap("v4")
    (OUT/"snd_run2.txt").write_text(said(R_("call static:ForestOverlay.Game.SoundProbe Report","call static:ForestOverlay.Game.SoundProbe End")[0])); R_(F+"Stop"); finish(m); print("took",round(time.time()-T0)); shots(OUT,["fa_"+k for k,_ in shotn]); (OUT/"at2.json").write_text(json.dumps(shotn)); logs2(L)
