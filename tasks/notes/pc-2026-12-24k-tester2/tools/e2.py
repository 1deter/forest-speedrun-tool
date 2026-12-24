"""item 9: e2.py esc|restart|quick|title"""
import sys; AR=sys.argv[1]; sys.argv=["x"]
from c1 import *
f=Path("C:/ForestCopies/t63/e"); ID="e2e-seamE"; L=Tail(); LS="static:TheForest.Utils.LocalPlayer Stats."; CK=B_+"Blood"; n=[]; at=dict(json.loads((f/"at.json").read_text())); CL="OverlayPlugin._host._modules[commandline]"
def shot(k): R_("shot %s_%s"%(AR,k),"wait .05"); n.append("%s_%s"%(AR,k))
def world(k):
    """flames near, bushes, visitor, own blood and skin"""
    fl=re.findall(r"\S+\(Clone\)#\S+",said(R_(F+"Flames")[0])); b=R_("find ForestOverlay.BushVisitor",F+"Bushes",CK,B_+"Skin","get player Transform.position")
    v=G.run("get ForestOverlay.BushVisitor Transform.position",errors_ok=True)[0]
    R_(F+"BRec %s/%s_%s.txt 9"%(f.as_posix(),AR,k),"wait .1",F+"Stop"); near_b=[p for p in (l.strip().split("|") for l in open(f/("%s_%s.txt"%(AR,k)))) if p[0] in("667.7,-691.5","658.1,-697.7")]
    print("  [%s] flames %s | visitor %s | %s | %s | %s | bushes %s, count %d"%(k,(len(fl),[q[:70] for q in fl[:3]]),(v.lines or [v.error])[0][-60:],said(b[2])[:60],said(b[3])[:60],b[4].lines[0][21:60],[(p[0],p[1][0],p[2][0],round(float(p[3])*float(p[4]),2)) for p in near_b],len([1 for l in R_("type BushDamage 200")[0].lines if "#" in l])),flush=True)
def jump(k,T,play=1.2):
    R_(*to(T-play,"false"),"wait %.2f"%play,"set %s %s.Paused true"%(P,C),"wait .4"); print(" ",k,b5("Clock")); shot(k)
def begin(quick=False):
    r=R_("tab close","select "+ID,"restart "+ID,"wait .6",'call %s %s.Execute "watch %s" true'%(P,CL,ID.replace("-"," ")),timeout=60); print("  /watch",said(r[-1])[:100])
    for _ in range(40):
        if on_(): break
        time.sleep(.1)
    print("  on",on_(),b5("Clock")); R_("set %s %s._camView FirstPerson"%(P,M))
dll(); dll5(); R_("set static:Cheats GodMode true","set static:Cheats NoEnemies true"); R_("tab close","select "+ID,"restart "+ID,"wait .6",timeout=60); a=st(AR+"_a"); world("start"); shot("start"); R_("wait .6")
if AR=="quick": R_("tp 640 95.1 -660 0","wait .6","capture e2e-seamE-ql","waitidle 30",timeout=60)
begin(); b=st(AR+"_b"); print("  start state / in it"); diff(a,b)
if AR=="esc":
    jump("burn",at["burn"]); jump("hit",at["hit"],.1); jump("bush",at["bush"],1.5); jump("hit2",at["hit"],.1); jump("clean",at["clean"],.1); jump("burn2",at["burn"],.1); R_("set %s %s.Paused false"%(P,C),"wait 1.2"); shot("burn2p"); jump("bush2",at["bush2"],1.5)
r=R_(*to(37.5,"false"),"wait 1.2",F+"Flames",F+"Bushes","shot %s_inside"%AR); n.append(AR+"_inside"); print("  inside:",re.findall(r"@R \S+|\w+\(Clone\)#",said(r[-3])),said(r[-2])[:200])
if AR=="esc2": R_("call %s %s.ToggleReplayCamera"%(P,M))
if AR=="restart": R_("restart "+ID,timeout=60)
if AR=="quick": R_("restore e2e-seamE-ql","waitidle 40",timeout=60)
if AR=="title": e2e.to_title(t); e2e.load_slot(t,5); dll(); dll5()
R_("wait .3"); shot("left"); world("left"); e=st(AR+"_e"); print("  on",on_(),"start state / after"); diff(a,e); time.sleep(4); shot("left4"); world("left4"); R_("tp 661.3 95.1 -691.5 90","wait 1.2"); shot("bushes"); logs_(L); print([l[-220:] for l in L() if re.search("xception|not all kept|not put back",l) and "Bridge #" not in l]); shots(f,n)
from PIL import Image,ImageDraw
o=Image.new("RGB",(4*480,-(-len(n)//4)*270))
for i,k in enumerate(n): w=Image.open(f/(k+".png")).convert("RGB").resize((480,270)); ImageDraw.Draw(w).text((5,250),k,fill="cyan"); o.paste(w,(i%4*480,i//4*270))
o.save("C:/ForestCopies/t63/e_%s.jpg"%AR,quality=80)
