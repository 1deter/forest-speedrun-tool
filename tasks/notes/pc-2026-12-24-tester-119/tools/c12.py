from g1 import *
import film as f
row=sys.argv[1]; LPX="static:TheForest.Utils.LocalPlayer "
def cnt(t): return len(re.findall(r"(?m)^#-?\d+",R(["type %s 5000 all"%t])))
R(["setting perf.gameloads "+row,"setting game.godmode off","set static:Cheats GodMode false","get static:Cheats GodMode","set static:Cheats NoEnemies true"]); p=os.path.getsize(q.LOG)
R(["set player PlayerStats.DeadTimes 1","call player PlayerStats.Hit 1000 true Physical"]); F=f.film(float(sys.argv[2])); f.sheet(F,"die_"+row)
print("\n".join(l[:200] for l in log(p,r"xception|full speed|Load \d|Death|eath|Load timing")))
print("hp",G(LPX+"Stats.Health"),"pos",P(),"buildings",cnt("BuildingHealth"),"enemies",cnt("mutantTypeSetup")); S("die_%s_end"%row,w=640)
