"""gp.py <tag> <blueprint>: T-1067, ShownPlace / LockPlace / icons before a capture, then after two restarts"""
from stag import *
import re
W=["Create.ShownPlace","Create.LockPlace","Create.CreateMode"]
def rd(): return ["get %s %s"%(LP,w) for w in W]+["get static:Scene HudGui.%s.activeSelf"%k for k in("PlaceIcon","RotateIcon")]
def show(t):
    v=re.findall(r"(?m)^(\S+) = (\S+)",t); return " ".join("%s=%s"%(a.replace("Create.","").replace("HudGui.","").replace(".activeSelf",""),b) for a,b in v)
def make(name,bp,mk=mk):
    q.bridge(["restart "+open("BASE").read(),"wait 1.5","call %s Create.OpenBook"%LP,"wait 2","call %s Create.CreateBuilding %s"%(LP,bp),"call %s Create.CloseTheBook false"%LP,"wait 1.5"])
    a=show(q.bridge(rd())); s=mk(name,[],None); return a,s
if __name__=="__main__":
    tag,bp=sys.argv[1:3]; out=open("../notes/prompts-%s.txt"%tag,"a",encoding="utf-8")
    def say(x): print(x,flush=True); out.write(x+"\n")
    import os
    if os.path.exists("GP_"+bp): a,s="(as before)",open("GP_"+bp).read()
    else: a,s=make("gp-"+bp,bp)
    open("GP_"+bp,"w").write(s); say("== %s, spot %s"%(bp,s)); say("  before the capture: "+a)
    for i in(1,2):
        t=q.bridge(["restart "+s,"wait 0.2"]+rd()+["echo SPLIT","wait 0.8"]+rd()+["shot gp-%s-%s-%d"%(tag,bp,i),"wait 0.3"]); x,y=re.split(r"(?m)^SPLIT",t,maxsplit=1); say("  restart %d: 0.2 s %s"%(i,show(x))); say("             1 s   %s"%show(y))
