"""me.py: T-2250 1 to 4 on the OPTIONS run"""
from br import *; import lib
from PIL import Image,ImageDraw
M="OverlayPlugin._host._modules[practicerun]"; C=M+"._clock"; ID=open("lastpm.txt").read().split("\n")[1].strip(); I="static:TheForest.Utils.LocalPlayer"
TG="call %s Inventory.TogglePauseMenu"%I; AL="get %s %s._barAlpha"%(P,M); BL="get player/player_BASE/LookObject/MainCamNew Blur.enabled"
def R_(*l): 
    r=G.run(*l,errors_ok=True); [print("   !",b.cmd[:80],b.error[:140]) for b in r if b.error]; return r
def to(T,pz="false"): return ["set %s %s._camSnap true"%(P,M),"set %s %s.T %.3f"%(P,C,T),"set %s %s.Paused %s"%(P,C,pz)]
def val(b): return e2e.parse_value(b.lines[0])
n=[]
def shot(k): n.append(k); return "shot "+k
def sheet(out,w=640,c=3):
    f=Path("C:/ForestCopies/t56"); shots(f,n); h=w*9//16; o=Image.new("RGB",(c*w,-(-len(n)//c)*h))
    for i,k in enumerate(n): im=Image.open(f/(k+".png")).convert("RGB").resize((w,h),Image.LANCZOS); ImageDraw.Draw(im).text((w//2-30,h-14),k,fill="yellow"); o.paste(im,((i%c)*w,(i//c)*h))
    o.save(f/out,quality=84)
def watch(view="FirstPerson"):
    if G.get(P,M+"._camOn")!="True":
        R_("tab close","select "+ID,"go "+ID,"wait 1.5","call %s %s.ToggleReplayCamera"%(P,M),"wait 2.5")
    print("on",G.get(P,M+"._camOn"),"length",G.get(P,C+".Duration")); R_("set %s %s._camView %s"%(P,M,view))
def show(r): print("  "," | ".join("%s %s"%(b.cmd.split(".")[-1][:14],val(b)) for b in r if b.cmd.startswith("get")))
if __name__=="__main__":
    m=t.log.mark(); watch()
    print("1, 2 playing"); show(R_(*to(17),"wait .5",AL,BL,shot("a_play"),TG,"wait .7",AL,BL,shot("a_own"),*to(17.2),TG,"wait .4",AL,BL,shot("a_back")))
    print("2 paused"); show(R_(*to(17.3,"true"),"wait .5",shot("b_play"),TG,"wait .7",AL,BL,shot("b_own"),TG,"wait .4",AL,BL,shot("b_back")))
    print("3 closed after the runner's"); show(R_(*to(17.3),"wait .4",TG,"wait .5",*to(38),"wait 1",BL,shot("c_own"),TG,"wait .6",AL,BL,shot("c_back")))
    print("on",G.get(P,M+"._camOn"),"T",G.get(P,C+".T")); sheet("me1.jpg")
    print("\n".join(l[25:240] for l in t.log.since(m).splitlines() if "Bridge #" not in l and re.search("xception|currentScheme|failed",l)))
