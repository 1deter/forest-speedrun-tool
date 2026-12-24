"""leave.py <case>...: item 5's leaves. a far end, b under the runner's menu, c RESTART, d WATCH twice (stops), d2 key's replay then WATCH, e to the end"""
from br import *; from r2b import *
ID="e2e-seam"; Z="call static:Zq1 "; f=Path(open("lastseam.txt").read()); C=M+"._clock"; at=dict(json.loads((f/"at.json").read_text())); PX=(653,-688)
BL=["get player/player_BASE/LookObject/MainCamNew Blur.enabled","get player/player_BASE/LookObject/MainCamNew/ParticleCam Blur.enabled","get static:TheForest.Utils.Scene Atmosphere.TimeOfDay","get static:UnityEngine.Time timeScale","get static:TheForest.Utils.LocalPlayer FpCharacter.Locked","get static:TheForest.Utils.LocalPlayer AnimControl.enabled"]
v=lambda b:(b.lines or [b.error or "?"])[0].split(" = ")[-1].split("  (")[0][:40]
def state(n,c):
    r=R_(*BL,Z+"Snap %s/%s_%s.txt"%(f.as_posix(),c,n),"shot %s_%s"%(c,n)); p=G.pos(); print("   %-6s blur %s %s tod %s scale %s locked %s anim %s | pos %s | bombs %s | %s"%((n,)+tuple(v(b) for b in r[:6])+([round(q,1) for q in p],bonus(29,2),said(r[6])[-40:])),flush=True); return p
def esc():
    import subprocess,lib
    r=subprocess.run([sys.executable,str(lib.R)+"/scripts/sendinput.py","key","0","01","0.06"],capture_output=True,text=True); print("   real Esc",(r.stdout+r.stderr).strip()[-120:])
def zd(c,a,b):
    A,B=[{l.split("|")[0]:l.split("|")[1:] for l in (f/("%s_%s.txt"%(c,n))).read_text().splitlines()} for n in(a,b)]; d=[k for k in B if A.get(k,[0]*4)[1:3]!=B[k][1:3]]; e=[k for k in B if A[k][3]!=B[k][3]]; print("   zones differ %d of %d, showing or not %d"%(len(d),len(B),len(e)),[(A[k][0],B[k][0],A[k][2][:20],B[k][2][:20]) for k in d[:3]],flush=True)
def waiton():
    for _ in range(40):
        if G.get(P,M+"._camOn")=="True": return True
        time.sleep(.25)
    print("   WATCH is not on")
for c in sys.argv[1:]:
    print("== "+c,flush=True); R_("tab close","select "+ID,probe("Stand",PX[0],PX[1],200),"wait 1"); amount(29,2); R_(put_(29,0,"BurningAmmo"),put_(29,1,"BurningAmmo"),"wait 1.5"); L=Tail(); p0=state("own",c)
    R_(*(["call %s %s.ToggleReplayCamera"%(P,M)] if c=="d2" else [Z+"Watch"])); waiton(); R_("wait 1.5","set %s %s._camView FirstPerson"%(P,M))
    print("   in the replay: T",G.get(P,C+".T"),"bombs",bonus(29,4))
    go=lambda T,pause="false":R_("set %s %s._camSnap true"%(P,M),"set %s %s.T %.3f"%(P,C,T),"set %s %s.Paused %s"%(P,C,pause))
    if c=="a": go(at["far"]); R_("wait 1","shot %s_rep"%c); esc()
    if c=="b": go(at["p1"]-.3); R_("wait .8","shot %s_rep"%c); esc()
    if c=="c": go(12); R_("wait 1.5","shot %s_rep"%c,"restart "+ID,timeout=60)
    if c in("d","d2"):
        go(26); R_("wait 1","shot %s_rep"%c); print("  ",said(R_(Z+"Watch")[0])); time.sleep(2.5); print("   camera after the second WATCH",G.get(P,M+"._camOn"),"T",G.get(P,C+".T"))
        if G.get(P,M+"._camOn")=="True": esc()
    if c=="e": go(at["far"]+.2); R_("wait 3","shot %s_rep"%c); print("   camera at the end",G.get(P,M+"._camOn"),"T",G.get(P,C+".T")); esc()
    R_("wait 2"); print("   camera",G.get(P,M+"._camOn")); p1=state("after",c); print("   moved from own place %.2f m"%e2e.dist(p0,p1)); zd(c,"own","after")
    R_("axis Vertical 1 0.6","wait .9"); print("   walked %.2f m"%e2e.dist(p1,G.pos())); R_("press Esc","wait .8","shot %s_menu"%c); r=R_(BL[0]); print("   own menu's blur",v(r[0])); R_("press Esc","wait .8"); r=R_(BL[0],BL[3]); print("   closed: blur",v(r[0]),"scale",v(r[1]))
    n=["%s_%s"%(c,k) for k in("own","rep","after","menu")]; shots(f,n); print("   log",[l for l in (q.split("]",1)[-1].strip()[:260] for q in L() if "Bridge #" not in q) if re.search(r"upgrade|Exception|not all kept|not put back|far views|playFMOD|Error|put back",l)])
from PIL import Image
o=Image.new("RGB",(1920,270*len(sys.argv[1:])))
for i,c in enumerate(sys.argv[1:]):
    for j,k in enumerate(("own","rep","after","menu")): o.paste(Image.open(f/("%s_%s.png"%(c,k))).convert("RGB").resize((480,270)),(j*480,i*270))
o.save("../leave_%s.jpg"%"".join(sys.argv[1:]),quality=82)
