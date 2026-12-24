"""ol.py: T-1691 step 5 (frames 0 to 6 s after a load, standing) then 4 (a run at once after a load, a weapon and a lit molotov first held in it), and its replay"""
from zl import *
import json; sys.path.insert(0,O+"/../cam"); import g as _g; e=_g.e2e; ctx=e.Context(e.Game(),e.Log(),None); I_="call static:TheForest.Utils.LocalPlayer Inventory."
def load():
    e.to_title(ctx); t=q.bridge(["type TitleScreen"]); h=re.search(r"(#-?\d+)  TitleSceneMain",t).group(1); q.bridge(["call %s TitleScreen.OnLoad"%h,"wait 1","call %s TitleScreen.OnSlotSelection 1"%h]); time.sleep(4); t0=time.time()
    while time.time()-t0<60:
        try:
            if '"' in q.bridge(["get static:TheForest.Utils.LocalPlayer ScriptSetup.pmControl.ActiveStateName"],60): break
        except SystemExit: pass
        time.sleep(.2)
    while time.time()-t0<60 and "LoadCam" in q.bridge(["type Camera"],60): time.sleep(.05)
def spk(): return [l for l in q.bridge([q.SPK,"get static:UnityEngine.Time frameCount"]).splitlines() if "returned" in l or "frameCount =" in l]
m=mark(); load(); print("screen gone"); spk(); 
for k in range(3): time.sleep(2); print("  %d-%d s"%(k*2,k*2+2),[x[:260] for x in spk()])
since(m,"Replay runner|xception|Spikes")
m=mark(); load(); T0=time.time(); shots=[]
R(["set static:Cheats GodMode true","call %s.Reload"%PR,"go zz7","select zz7","call static:System.Reflection.Assembly LoadFrom "+DLL,"axis Vertical 1 .6","wait .3",I_+"Equip 80 false"]); print("run asked %.1f s after the screen"%(time.time()-T0))
R(["wait 1.6","shot ol_axe_r","get %s._timer.Run.Recorder.Elapsed"%M]); el=lambda: float(G(M+"._timer.Run.Recorder.Elapsed")); a=el()
R([I_+"AddItem 71 1 true false null",I_+"Equip 71 false","wait 1.8","press Lighter","wait 2.2","shot ol_mol_r"]); b=el(); R([I_+"StashEquipedWeapon false","wait .6"])
z("set %s._probe._allTypes null"%BR,"call %s._probe._typeCache.Clear"%BR,"call static:Zp1 Go -52 -693 45",show=False); time.sleep(17); since(m,"Replay runner|finished|aborted|xception"); print("axe",a,"molotov",b); json.dump([a,b],open("ol.json","w"))
watch()
for n,t in(("axe",a),("mol",b)): seek(t-.15); play(); time.sleep(.1); play(True); R(["wait .4","shot ol_%s_w"%n]); print(G(M+"._clock.T"),end=" ")
esc()
