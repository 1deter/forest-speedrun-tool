"""bw.py <who> [stay]: WATCH the run of br.py; at each moment forward, then back: what is drawn against the run's list; pictures beside the run's"""
from br import *; import json,importlib,collections
from PIL import Image,ImageDraw
sys.path.insert(0,W+r"\scripts"); ab=importlib.import_module("all-blueprints")
T=json.load(open(BO+"T.json")); who=sys.argv[1]; ST=list(T)
rd=lambda f:ab.things(open(f,encoding="utf-8").read())
def at(t,stage,tag,shot=True):
    return ["set %s._clock.Paused true"%RM,"set %s._camSnap true"%RM,"set %s._clock.T %.3f"%(RM,t),"wait .9","call "+PR+"Drawn %s %s 16 %s%s.%s.txt"%(CX,CZ,BO,tag,stage)]+(["shot bw_%s_%s"%(tag,stage),"wait .1"] if shot else [])
def rep(tag,order):
    for s in order:
        d=ab.differences(rd(BO+"run.%s.txt"%s),rd(BO+"%s.%s.txt"%(tag,s)))
        c=collections.Counter((x[0],x[1].mesh[:26],x[1].root[:34]) for x in d); print(" %-10s %3d in run, %d differ"%(s,len(rd(BO+"run.%s.txt"%s)),len(d)),"; ".join("%s %s <%s> x%d"%(*k,n) for k,n in c.most_common(7)))
if __name__=="__main__":
    p=os.path.getsize(q.LOG)
    print(R(["call "+PR+"Away","tab close","select "+SP,"go "+SP,"wait 2","call %s.ToggleReplayCamera"%RM,"wait 2","get %s._camOn"%RM,"get %s._clock.Duration"%RM,"get %s._buildings._shown"%RM],60)[-330:])
    print("forward"); R(sum([at(T[s],s,who+"F") for s in ST],[]),90); rep(who+"F",ST)
    b=[s for s in ST[::-1]]; print("back"); R(sum([at(T[s],s,who+"B",False) for s in b],[]),90); rep(who+"B",b)
    print("\n".join(log(p,"Replay|rror|xception"))[:1800])
    n=["bp_WallEx","up_WallEx","up_Cross","hit2","end"]; o=Image.new("RGB",(1800,340*3)); 
    for i,k in enumerate(n):
        for j,f in enumerate(("br_run_%s"%k,"bw_%sF_%s"%(who,k))):
            m=Image.open(os.path.join(q.DIR,f+".png")).convert("RGB").resize((450,253)); ImageDraw.Draw(m).text((150,3),("run " if j==0 else "replay ")+k,fill="cyan"); c=(i%2)*2+j; o.paste(m,(c*450,i//2*258))
    o.save(SH+"/bw_%s.jpg"%who,quality=88)
