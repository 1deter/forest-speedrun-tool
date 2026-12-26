# step 9: one death on the surface, enemies on
from g8 import *
foes(); rs('e2e-g-camp',1); foes(); move(); rr('set %s OverlayPlugin._host._modules[deathtools]._godModeCfg.Value false'%e2e.PLUGIN,'wait 0.3',errors_ok=True); L=Log2(); a=look('before'); rr('set static:Cheats GodMode false',errors_ok=True); run('call player PlayerStats.Hit 1000 true Physical')
T0=time.time(); at=At(T0)
for s in (2,8,16,24):
    at(s); look('dead +%d'%s,None,None,None,'die-%d'%s if len(sys.argv)<2 else None); print('   dead',val(rr('get %s Stats.Dead'%ME)[0]),'view',val(rr('get %s Inventory.CurrentView'%ME)[0]))
rr('set %s OverlayPlugin._host._modules[deathtools]._godModeCfg.Value true'%e2e.PLUGIN,errors_ok=True); foes(); rr('release all','tp 428 79 -4 270','wait 0.3',errors_ok=True); at=At(time.time()); at(2); look('out +2'); at(11); look('out +11'); logs_(L)
for x in L.since(r'hooked|[Dd]ied|[Dd]eath'):
    if 'Bridge #' not in x: print('  LOG',x[:260])
run('get static:Cheats GodMode')
if len(sys.argv)<2: sheet('die',*['die-%d'%s for s in (2,8,16,24)],w=640)
