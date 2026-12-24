"""c1.py [dry]: recorder cost with cannibals near: calm, 8 alight, 10 burning bodies. Bridge only, no real input."""
from pt import *
import act
dry="dry" in sys.argv; RT=act.RC; MC="static:TheForest.Utils.Scene MutantControler."; SP="s-28a000000008"; p=os.path.getsize(q.LOG)
dc=re.findall(r"^(#-?\d+)",R(["find DebugConsole 5000 all"]),re.M)[0]
def alive():
    n=int(re.search(r"Count = (\d+)",R(["get %sactiveCannibals.Count"%MC])).group(1)); t=R(["get %sactiveCannibals[%d]"%(MC,i) for i in range(n)]+["get %sactiveCannibals[%d].transform.position"%(MC,i) for i in range(n)],90)
    h=re.findall(r"\] = (#-?\d+) '([^']*)'",t); ps=[tuple(float(v) for v in m.split(",")) for m in re.findall(r"position = \(([^)]*)\)",t)]
    v=[(a,b) for (a,b),c in zip(h,ps) if (c[0]-650)**2+(c[2]+690)**2<45**2 and "creepy" not in b]
    if not v: return []
    t=R(["inspect "+a for a,_ in v],90); return [(x,"") for x in re.findall(r"(#-?\d+) mutant_\S*_BASE",t)]
def burn(al): R([c%a for a,_ in al for c in ("call %s EnemyHealth.setFireDouse","call %s EnemyHealth.Burn")])
def prof(tag,sec):
    R(["call %s.ToggleProfiler"%M,"wait .6"]); pr=Prof(["SampleActors","ActorReader.","BodyWatch."]); t0=time.time()
    while time.time()-t0<sec: time.sleep(2.5); pr.read()
    print("==",tag,"following",G(RT+"._actors.Following"),"frame",ftime(2),"ms"); pr.end(); R(["call %s.ToggleProfiler"%M,"wait .5"]); print("   frame, profiler off: %.3f ms"%ftime(4),"following",G(RT+"._actors.Following"))
R(["set static:Cheats GodMode true","set static:Cheats NoEnemies false","set static:TheForestAtmosphere Instance.TimeOfDay 60","select "+SP,"tp 650 95.3 -690 0","call %s DebugConsole._killallenemies on"%dc,"wait 4"]+["call %s DebugConsole._spawnmutant male"%dc]*13+["wait 5"],90)
print("near",len(alive())); R(["restart "+SP,"wait .8","axis Vertical 1 1","wait 1.2"]); print("state",G(RT+".Run.Recorder.State"),"near",len(alive()))
S("c0",w=640); prof("calm",2 if dry else 12)
al=alive(); burn(al); time.sleep(2.5); print("alight",[x[:5] for x in re.findall(r"onFire = (\w+)",R(["get %s EnemyHealth.onFire"%a for a,_ in al]))]); S("c1",w=640);
al=alive(); R([c%a for a,_ in al for c in ("set %s EnemyHealth.Health 1","call %s EnemyHealth.Hit 5")]); k=len(al); print("fires",R(["get static:ForestOverlay.Game.ActorFire Live.Count"])[-60:-20].strip())
print("killed",k); prof("dying, bodies burn",12); S("c2",w=640); prof("bodies lie",4 if dry else 12); S("c3",w=640)
R(["call %s.AbortRun"%RT,"wait 1.5"]); print("\n".join(x[:230] for x in log(p,"[Bb]urning|bodies|actors:|xception|finished|took over|recorded N|dead body")[-14:])); sheet=__import__("k").sheet; sheet("C",["c0","c1","c2","c3"],c=2,w=640)
