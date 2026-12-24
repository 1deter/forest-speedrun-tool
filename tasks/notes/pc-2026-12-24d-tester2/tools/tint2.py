"""tint2.py: item 4 steps 3 and 4"""
from tint import *; import shutil
f,sp=open("lastpm.txt").read().split("\n"); f=Path(f); M=S.M; C=M+"._clock"; at=dict(json.loads((f/"at.json").read_text())); from r2b import Tail
L=Tail(); tg="call %s %s.ToggleReplayCamera"%(P,M)
OPT=click('"HudGui/PauseMenu/Panel - Main/Button - Options"'); own=["press Esc","wait .8",OPT,"wait .8",click(D%"Display/Button - GamePlay"),"wait .7"]; shut=["press Esc","wait .8","press Esc","wait .8"]
if G.get(P,M+"._camOn")=="True": G.run(tg,"wait 2")
n=[]
def go(k,*post): n.append(k); return list(post)+["shot "+k,"wait .15"]
hx,hz=json.loads((f/"hut.json").read_text())
G.run("tab close","select "+sp,"go "+sp,"wait 1",probe("Stand",hx,hz-16,0),"wait 1",*own); G.run(*go("s3_own0"),*shut)
G.run(tg,"wait 3","set %s %s._camView FirstPerson"%(P,M))
to=lambda k,d=.004:["set %s %s.Paused true"%(P,C),"set %s %s._camSnap true"%(P,M),"set %s %s.T %.4f"%(P,C,at[k]+d),"wait .7"]
G.run(*to("t0"),*go("s3_t0"),*to("t2"),*go("s3_t2"),*to("ctl"),*go("s3_ctl"),timeout=60)
for v,a in(("first",["_camView FirstPerson"]),("third",["_camView ThirdPerson"]),("free",["_camView FreeCam","_camView Free"])):
    G.run(*to("w"),*["set %s %s.%s"%(P,M,q) for q in a],"wait .8",*go("s4_%s_a"%v),"press Esc","wait .9",*go("s4_%s_menu"%v),"press Esc","wait .9",*go("s4_%s_b"%v),timeout=60,errors_ok=True)
G.run("set %s %s._camView FirstPerson"%(P,M),tg,"wait 2"); G.run(*own); G.run(*go("s3_own1")); print("own",G.get(TI,"UIPopupList.value"),G.get(OP,"UISlider.value")); G.run(*shut)
r=G.run("fields static:PlayerPreferences")[0]; print([l.strip() for l in r.lines if re.search("GhostTintNum|GhostTintOpacity =",l)])
G.run("press Esc","wait .9",*go("s4_out_menu"),"press Esc","wait .8"); shots(f,n)
from PIL import Image,ImageDraw
def sheet(names,out,w=640,h=360,c=3):
    o=Image.new("RGB",(c*w,-(-len(names)//c)*h))
    for i,k in enumerate(names):
        im=Image.open(f/(k+".png")).convert("RGB").resize((w,h),Image.LANCZOS); ImageDraw.Draw(im).text((w-110,h//2),k,fill="yellow"); o.paste(im,(i%c*w,i//c*h))
    o.save(f/out,quality=85); print(f/out)
sheet([k for k in n if k.startswith("s4")],"s4.jpg")
o=Image.new("RGB",(1500,900))
for i,k in enumerate(["run_t0","rep_t0","s3_t0","run_t1","rep_t1","s3_ctl","run_t2","rep_t2","s3_t2","s3_own0","s3_own1"]):
    im=Image.open(f/(k+".png")).convert("RGB").crop((940,190,1640,330)).resize((500,100)); im2=Image.new("RGB",(500,220)); im2.paste(im,(0,20)); ImageDraw.Draw(im2).text((5,3),k,fill="yellow"); o.paste(im2,(i%3*500,i//3*220))
o.save(f/"rows.jpg",quality=90)
print("log",[l[:250] for l in L() if re.search("Exception|swatch|failed|\\[Error",l) and "Bridge #" not in l])
