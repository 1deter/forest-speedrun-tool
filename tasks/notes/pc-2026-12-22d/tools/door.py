import re,os,time,quick as q
from mk import mk
os.makedirs("../notes",exist_ok=True); out=open("../notes/pr107-door-88a778ee.txt","a",encoding="utf-8")
def say(s): print(s,flush=True); out.write(s+"\n")
D="Sections/GlassOffice_A/USABLE/GlassWallDoor_Corridor/Trigger"
t=q.bridge(["type AutomatedDoorSystem all max=40"]); H=re.search(r"(#-?\d+)  "+re.escape(D),t).group(1)
def st(l):
    t=q.bridge(["get %s AutomatedDoorSystem.%s"%(H,f) for f in ("_alpha","_state","_locked","enabled","_doors[0]._target.localPosition")]+["get static:TheForest.Utils.LocalPlayer Transform.position"])
    say(l+": "+" | ".join(x.strip()[:90] for x in t.splitlines() if " = " in x or "error" in x and x.startswith("<")))
FAR="tp -249 -359 1078.4"; NEAR="tp -243.3 -359 1078.4"
def shot(n): q.bridge(["shot "+n,"wait 0.3"])
q.bridge(["call %s AutomatedDoorSystem.Unlock"%H,FAR,"wait 2.5"]); st("far from the door"); shot("d-far")
q.bridge([NEAR,"wait 2"]); st("at the door"); shot("d-near")
P="get %s AutomatedDoorSystem.%s"
RD=[P%(H,f) for f in ("_alpha","_state","enabled","_doors[0]._door.localPosition","_doors[0]._closedPosition.localPosition","_doors[0]._openedPosition.localPosition")]
def rows(t):
    v=[x.split(" = ",1)[1].rsplit("  (",1)[0] for x in t.splitlines() if " = " in x]; return "alpha %s, %s, moving %s, leaf %s (shut %s, open %s)"%tuple(v[:6])
def rs(s,lab):
    pos=os.path.getsize(q.LOG)
    a=q.bridge(["restart "+s]+RD); b=q.bridge(["wait 2"]+RD); shot(lab.replace(" ","-"))
    say("%s, right after: %s\n%s, 2 s on: %s"%(lab,rows(a),lab,rows(b)))
    say("   log: "+" / ".join(re.findall(r"sliding doors:[^|\n]*",q.log_since(pos)) or ["no sliding door line"]))
q.bridge([FAR,"wait 2.5"]); A=mk("t1-doorshut",[],None); say("captured shut: "+rows(q.bridge(RD)))
for i in (1,2): q.bridge([NEAR,"wait 2"]); say("opened: "+rows(q.bridge(RD))); rs(A,"shut restart %d"%i)
rs(A,"shut restart 3 at once")
q.bridge([NEAR,"wait 2"]); O=mk("t1-dooropen",[],None); say("captured open: "+rows(q.bridge(RD)))
for i in (1,2): q.bridge([FAR,"wait 2.5"]); say("closed: "+rows(q.bridge(RD))); rs(O,"open restart %d"%i)
