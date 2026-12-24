"""ico.py rec | recoff | watch <tag>: T-1551 3, 6, 7, 9"""
from br import *; from r2b import R_,amount,put_,LP,Tail; from PIL import Image,ImageDraw
Z="call static:Zq1 "; M=G.mod(ab.RECORDER); C=M+"._clock"; mode=sys.argv[1]; J=Path("lastico.json"); tg="call %s %s.ToggleReplayCamera"%(P,M)
if G.get(P,M+"._camOn")=="True": R_(tg,"wait 2")
class S_: pass
_D='"HudGui/PauseMenu/LeftScreenAnchor/Panel - Options/Option Panel_Graphics(Clone)/Window/DynamicAspectRatioContainer/%s"'
def menu(v):
    c=lambda o:"call %s GameObject.SendMessage OnClick"%o; I=_D%"GamePlay/Interface/Option - OverlayIcons/Popup List"
    r=R_("press Esc","wait .8",c('"HudGui/PauseMenu/Panel - Main/Button - Options"'),"wait .9",c(_D%"Display/Button - GamePlay"),"wait .7","set %s UIPopupList.value %s"%(I,v),"wait .4","get %s UIPopupList.value"%I,"press Esc","wait .8","press Esc","wait .8","get static:PlayerPreferences ShowOverlayIcons"); print("icons row",r[-5].lines or r[-6].lines,r[-1].lines)
if mode in("rec","recoff"):
    f=folder("ico"); A.only=["Shelter","StickMarker"]; S=S_(); S.f=f; S.T=T=ab.Test(t,f,A); S.M=M; at=[]
    R_(*["set static:Cheats %s true"%c for c in ("GodMode","InfiniteEnergy","NoEnemies","Creative")],"tab close","call %s %s._timer.SelectComparison Best"%(P,M))
    R_("call static:System.Reflection.Assembly LoadFrom C:/ForestCopies/t53/probe/out/Zq1.dll","set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear")
    R_(probe("Stand",650,-693,0),"wait 1"); T.spread(); print("kinds",[l for l in (f/"kinds.txt").read_text(encoding="utf-8").splitlines() if re.search("marker|flag",l,re.I)][:4]); layout(T,{"h1":"Shelter","fl":"StickMarker"} if mode=="rec" else {"h1":"Shelter"}); T.spot(); R=Rec(S,None)
    def look(n,*pre):
        r=R.do(*pre,T.clock(),"shot run_"+n); at.append([n,[float(e2e.parse_value(b.lines[0]).split()[0]) for b in r if "Elapsed" in b.cmd][-1]])
    hx,hz=T.plots["h1"]; T.plots["h2"]=(hx+36,hz); T.width["h2"]=T.width["h1"]
    if mode=="recoff": menu("OFF")
    try:
        R.begin()
        if mode=="rec":
            for a in("h1","h2"): put(R,a,"Shelter")
            put(R,"fl","StickMarker"); mx=hx+18
            print("home",[(q[1]) for q in near("HomeIcon",mx,hz,40)]); fx,fz=T.plots["fl"]
            for l in R_("type OverlayIcon 5000 max=60")[0].lines[:12]: print("  ",l[:130])
            look("flag",probe("Stand",fx,fz-9,0),"wait 1"); look("d20",probe("Stand",mx,hz-20,0),"wait 1.2"); look("d70",probe("Stand",mx,hz-70,0),"wait 1.5")
            R_(Z+"Go %.1f %.1f 6"%(mx,hz-22))
            for k in range(22): look("in%d"%k,"wait .2")
            R_("wait .5"); R_(Z+"Go %.1f %.1f 6"%(mx,hz-70))
            for k in range(22): look("out%d"%k,"wait .2")
        else: put(R,"h1","Shelter"); look("off9",probe("Stand",hx,hz-9,0),"wait 1.5"); look("off20",probe("Stand",hx,hz-20,0),"wait 1.5"); look("off40",probe("Stand",hx,hz-40,0),"wait 1.5")
        m=t.log.mark(); R_("tp %.2f %.2f %.2f 0"%T.end,"wait 0.5"); print("finished",t.log.wait(r"finished in (\S+)",m,20,"finish").group(1))
    finally:
        if mode=="recoff": menu("ON")
    shots(f,["run_"+a[0] for a in at]); J.write_text(json.dumps([str(f),ab.SPOT,at])); print(f)
if mode=="watch":
    f,sp,at=json.loads(J.read_text()); f=Path(f); tag=sys.argv[2]; L=Tail(); R_("tab close","select "+sp,tg,"wait 3","set %s %s._camView FirstPerson"%(P,M)); print("on",G.get(P,M+"._camOn"))
    l=[]
    for n,c in at: l+=["set %s %s.Paused true"%(P,C),"set %s %s._camSnap true"%(P,M),"set %s %s.T %.4f"%(P,C,c+.004),"wait .35","shot %s_%s"%(tag,n),"wait .05"]
    R_(*l,timeout=120); shots(f,["%s_%s"%(tag,a[0]) for a in at]); print("log",[q.split("]",1)[-1].strip()[:240] for q in L() if "Bridge #" not in q and re.search("Replay icons|Exception|\\[Error|not in the game",q)])
def yellow(p):
    """middle of every clump of house yellow in the upper view, as (x, y, n)"""
    im=Image.open(p).convert("RGB").resize((960,540)); return im
