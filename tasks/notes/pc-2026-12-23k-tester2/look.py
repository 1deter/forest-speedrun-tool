"""look.py <folder> <from> <to> <label for place> : attaches to the open game, plays the replay from a time, samples lists by the replay clock"""
from br import *
def attach(f):
    class S_: pass
    S_.M=G.mod(ab.RECORDER); S_.f=Path(f)
    class T_: pass
    S_.T=T_; T_.folder=S_.f; R=Rec(S_,None); R.at=json.loads((S_.f/"at.json").read_text()); R.c=S_.M+"._clock"; return R
def watch(R):
    if G.get(P,R.S.M+"._camOn")!="True":
        spot=[l for l in open(e2e.LOG_FILE if hasattr(e2e,"LOG_FILE") else r"C:\ForestCopies\2\BepInEx\LogOutput.log",encoding="utf-8",errors="replace") if "e2e-blueprints-" in l][-1]; spot=re.search(r"e2e-blueprints-\d+",spot).group(0)
        G.run("tab close","select "+spot,"go "+spot,"wait 2","call %s %s.ToggleReplayCamera"%(P,R.S.M),"wait 2")
    G.run("set %s %s._camView FirstPerson"%(P,R.S.M)); print("camera",G.get(P,R.S.M+"._camOn"),"length",G.get(P,R.c+".Duration"))
def play(R,t0,x,z,rad,n,gap,tag,shot=True):
    """plays at 1x from t0, n samples; returns [(clock, list)]"""
    L=["set %s %s.Paused true"%(P,R.c),"set %s %s._camSnap true"%(P,R.S.M),"set %s %s.T %.3f"%(P,R.c,t0),"wait 1","set %s %s.Paused false"%(P,R.c)]
    for k in range(n): L+=["wait %s"%gap,"get %s %s.T"%(P,R.c),probe("Drawn",x,z,rad,R.f/("%s%02d.play.txt"%(tag,k)))]+(["shot %s%02d"%(tag,k)] if shot else [])
    r=R.do(*L,"set %s %s.Paused true"%(P,R.c)); c=[float(e2e.parse_value(b.lines[0]).split()[0]) for b in r if b.cmd.startswith("get ")]
    if shot: shots(R.f,["%s%02d"%(tag,k) for k in range(n)])
    return [(c[k],ab.things((R.f/("%s%02d.play.txt"%(tag,k))).read_text(encoding="utf-8"))) for k in range(n)]
import collections
def tell(s):
    for c,l in s: print("  %7.2f"%c,dict(collections.Counter((q.sort[:4]+" "+q.root[:22]) for q in l if "ForestOverlay" in q.root)),[(q.mesh,[round(v,1) for v in q.p]) for q in l if q.sort in("light","particles") and "ForestOverlay" in q.root][:6])
def sheet(R,tag,n,cols=4,w=480):
    from PIL import Image; h=w*9//16; o=Image.new("RGB",(cols*w,-(-n//cols)*h))
    for k in range(n): o.paste(Image.open(R.f/("%s%02d.png"%(tag,k))).convert("RGB").resize((w,h)),(k%cols*w,k//cols*h))
    p=R.f/("play_%s.jpg"%tag); o.save(p,quality=80); print(p)
if __name__=="__main__":
    R=attach(sys.argv[1]); watch(R); a={q[0]:q for q in R.at}
    _,x,z,rad,c,_=a["standA_lit"]; tell(play(R,c[0]-4,x,z,rad,8,.8,"lit")); sheet(R,"lit",8)
    _,x,z,rad,c,_=a["standA_a"]; tell(play(R,c[0]-.6,x,z,rad,16,.03,"brk",False)); tell(play(R,c[0]+.3,x,z,rad,12,.8,"aft")); sheet(R,"aft",12)
