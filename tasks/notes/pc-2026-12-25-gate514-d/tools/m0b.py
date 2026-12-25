from pm import *
god(); t=time.time(); C='call %s '%ME
import shutil as sh_
for d in ('runs/e2e-g-mk',): sh_.rmtree(e2e.CONFIG/d,ignore_errors=True)   # this session's own test run
rr('call %s %s.Reload'%(e2e.PLUGIN,g.mod('practice')),'select e2e-g-mk','restart e2e-g-mk','wait 1',errors_ok=True); print('holding',f.holding(g))
rr('axis Vertical 1 0.2','wait 0.5',errors_ok=True); craft(80,42,1)
rr('tp 645 95.15 -693 90','wait 0.6','press Esc','wait 0.8','call static:ForestOverlay.Game.MenuClose IfOpen','wait 0.6','tp 642.5 95.15 -693 90','wait 2.5',errors_ok=True); shot('m0-before-end')
rr('tp %.2f %.2f %.2f 270'%(f.END,f.Y,f.Z),'wait 2.5'); print([p.name for p in (e2e.CONFIG/'runs'/'e2e-g-mk').glob('*')]); rr('call %s %s.CloseResults'%(e2e.PLUGIN,g.mod('runresults')),'tab close',errors_ok=True)
print('took %.0f'%(time.time()-t))
