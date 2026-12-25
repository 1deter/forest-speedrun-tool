# the wait after a Full load to ld2: time scale, hold and logs from the restart on
from q import *
OFF='set static:Cheats NoEnemies false'; T='get static:UnityEngine.Time '
for how in ('land','swim'):
    rs('e2e-g-ax3',2); rr('set static:Cheats GodMode true',OFF)
    if how=='swim': swim()
    L=Log2(); rr('restart e2e-g-ld2',timeout=60,errors_ok=True); t0=None; last=None; e=time.time()+9
    while time.time()<e:
        v=[val(x) for x in many([T+'realtimeSinceStartup',T+'timeScale','get %s Inventory.Logs._logs'%ME])]; h=f.holding(g); t0=t0 or float(v[0]); k=(v[1],v[2],h)
        if k!=last: print(how,'%.2f s'%(float(v[0])-t0),'time scale',v[1],'logs',v[2],'holding',h,flush=True); last=k
        time.sleep(.05)
    for x in L.since(r"Run 'e2e-g-ld2'|logs 0 ->"):
        if 'Bridge #' not in x: print('  LOG',re.sub(r'^\[[^]]*\] *','',x)[:200])
    real('key',0.1,'39','0.08'); rr('wait .5','call %s OverlayPlugin._host._modules[runtimer].AbortRun'%e2e.PLUGIN,errors_ok=True)
