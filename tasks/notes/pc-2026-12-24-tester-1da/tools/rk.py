"""rk.py <tag>: ten steaks on two racks; frame time in a replay against live play, longest frame at WATCH and ESC (T-2151 10); a run with OPTIONS: the first WATCH after a load (T-1670 6)"""
from br import *
FD=r"C:/Users/user/AppData/Local/Temp/claude/s/765247320262/scratchpad/r/fr/out/Fr1.dll"
PM='"HudGui/PauseMenu/Panel - Main/Button - %s"'; O='"HudGui/PauseMenu/LeftScreenAnchor/Panel - Options/Option Panel_Graphics(Clone)/%s"'
click=lambda o:"call %s GameObject.SendMessage OnClick"%o
def fr(*L):
    r=G.run("call static:Fr1 Go",*L,"call static:Fr1 End"); return re.search(r'"(frames.*)"',r[-1].lines[0] if r[-1].lines else str(r[-1])).group(1)
with Session("rk"+sys.argv[1],["DryingRackLite"]) as S:
    T=S.T; T.spread(); layout(T,{"r1":"DryingRackLite","r2":"DryingRackLite"}); T.spot(); R=Rec(S,None); X,Z=T.plots["r1"]; TG="call %s %s.ToggleReplayCamera"%(P,S.M)
    G.run("call static:System.Reflection.Assembly LoadFrom "+FD,"set %s OverlayPlugin._host._modules[bridge]._probe._allTypes null"%"BepInEx_Manager","call BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear")
    for a in("r1","r2"):
        x,z,w=put(R,a,"DryingRackLite"); h=near("DryingRack",x,z,4)[0][0]
        c=G.run("get %s DryingRack.foodItems[0]._cookPrefab"%h)[0].lines[0]; c=re.search(r"#-?\d+",c).group(0); G.run(probe("Stand",x,z-1.5,0),"wait .5",*["call %s DryingRack.SpawnFoodPrefab %s"%(h,c)]*5)
    print("cooks",len(near("Cook",X,Z,40)),flush=True)
    R.begin(); R.do(probe("Stand",X,Z-3,0),"wait 3",T.clock(),"press Esc","wait 1",click(PM%"Options"),"wait 1",click(O%"Window/DynamicAspectRatioContainer/Display/Button - GRAPHICS"),"wait .8","shot rk_opt","press Esc","wait .6","press Esc","wait .8","shot rk_out",T.clock(),"wait 10"); R.finish(); R.at=[]
    print("live ",[fr("wait 5")for _ in range(3)][-1],flush=True)
    G.run(TG,"wait 2")if G.get(P,S.M+"._camOn")=="True" else 0
    for k in range(4):
        print("WATCH",fr(TG,"wait 2"),"on",G.get(P,S.M+"._camOn"),flush=True)
        if k==0: G.run("set %s %s._camView FirstPerson"%(P,S.M))
        for j in range(3): G.run("set %s %s.Paused false"%(P,R.c),"set %s %s.T 8.5"%(P,R.c),"wait .5"); print("  replay",fr("wait 5"),G.get(P,R.c+".T"),flush=True)
        if k==0: print("  menu first shows",[(G.run("set %s %s.T 2.5"%(P,R.c),"wait .3"),fr("wait 2.5"))[1] for _ in(0,1)]); G.run("set %s %s.T 6"%(P,R.c),"wait .4","shot rk_rep")
        print("ESC  ",fr(TG,"wait 2")); print("  live ",fr("wait 5"),flush=True)
    shots(S.f,["rk_opt","rk_out","rk_rep"]); print(S.f)
    e2e.to_title(t); e2e.load_slot(t,1); G.run("set static:Cheats GodMode true","set static:Cheats NoEnemies true"); sp=[l for l in open(e2e.LOG,encoding="utf-8",errors="replace") if "e2e-blueprints-" in l][-1]; sp=re.search(r"e2e-blueprints-\d+",sp).group(0)
    G.run("tab close","select "+sp,"go "+sp,"wait 2"); m=t.log.mark(); print("first WATCH after a load",fr(TG,"wait 4"),"on",G.get(P,S.M+"._camOn"))
    G.run("set %s %s.Paused false"%(P,R.c)); print("  menu first shows",[(G.run("set %s %s.T 2.5"%(P,R.c),"wait .3"),fr("wait 2.5"))[1] for _ in(0,1)]); G.run(TG,"wait 1"); logs()
