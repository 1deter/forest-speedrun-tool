"""s18c.py: the dive replayed (logged), ESC in the middle of each effect, the watcher's own grey and health back, swimming after ESC under the lake"""
import wp
P="call static:RD534Pv "; ST="static:TheForest.Utils.LocalPlayer Stats."; W="R.Watch C:/ForestCopies/x3/runs/%s.run %s"
L=["set static:Cheats GodMode false","restart s-71a000000001","waitidle 30","wait 2",W%("s18b","s-71a000000001"),"wait 2.5",P+"On w18c.txt","R.Seek 0.6","R.Go","wait 7",P+"Note ESC_LAKE","R.At 4 FirstPerson 100","R.Go","wait 0.5","shot c18lake","R.Stop","wait 0.05",P+"FxNow","shot c18lakeesc","wait 2",P+"FxNow","shot c18lakeesc2"]
for n,t in (("hit",0.75),("blast",4.4),("frost",13.0),("grey",17.4)): L+=[P+"Note "+n]+(["set %sHealth 9"%ST,"wait 0.8",P+"FxNow","shot c18own"] if n=="grey" else [])+["restart s-51a000000003","waitidle 20","wait 0.5"]*(n!="grey")+[W%("s18","s-51a000000003"),"wait 2.2","R.At %s FirstPerson 100"%t,"wait 0.3","shot c18%s"%n,"R.Stop","wait 0.05",P+"FxNow","shot c18%sesc"%n]
L+=["wait 1",P+"FxNow",P+"Off","get %sHealth"%ST,"set %sHealth 100"%ST,"set static:Cheats GodMode true"]
for c,t in wp.go("\n".join(L),90,True):
    if "FxNow" in c or "get" in c or "rror" in t: print(c[-30:],"=>",t[:260])
