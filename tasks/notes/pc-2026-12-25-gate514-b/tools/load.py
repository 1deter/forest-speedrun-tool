from lab import *
t=ctx(); e2e.to_title(t); e2e.load_slot(t,5)
rr('set static:Cheats GodMode true','set static:Cheats NoEnemies true','wait 1.5',errors_ok=True)
W='static:TheForest.Utils.Scene'
for q in ('activeCannibals','activeWorldCannibals','activeInstantSpawnedCannibals'): print(q,[l for l in rr('get %s MutantControler.%s.Count'%(W,q),errors_ok=True)[0].lines])
print(loghands(),e2e.fmt(g.pos()))
