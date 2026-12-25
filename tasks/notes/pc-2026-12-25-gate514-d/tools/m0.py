from pm import *
size(1920,1080); god(); t=time.time()
rr('restart e2e-g-plain','wait 1',errors_ok=True); go_flat(); mkspot('e2e-g-mk',start='event first-input')
rr('select e2e-g-mk','restart e2e-g-mk','wait 1',errors_ok=True); print('holding',f.holding(g))
rr('axis Vertical 1 0.5','wait 0.6','press Inventory','wait 1.2','press Inventory','wait 1','axis Vertical 1 1','wait 1.1','press Inventory','wait 1.2','press Inventory','wait 1','axis Horizontal 1 1','wait 1.1','press Inventory','wait 1.2','press Inventory','wait 1',errors_ok=True)
rr('tp %.2f %.2f %.2f 270'%(f.END,f.Y,f.Z),'wait 2'); print([p.name for p in (e2e.CONFIG/'runs'/'e2e-g-mk').glob('*')]); rr('call %s %s.CloseResults'%(e2e.PLUGIN,g.mod('runresults')),'tab close',errors_ok=True)
rr('fields %s OverlayPlugin._host._modules[practicerun]._clock'%e2e.PLUGIN)
print('took %.0f'%(time.time()-t))
