# rl.py: Views > RUN LINES with the ghost as a figure and as a marker
from q import *
print(val(rr('get %s %s._showLines'%(e2e.PLUGIN,RUN))[0])); rr('set %s %s._showLines true'%(e2e.PLUGIN,RUN),errors_ok=True)
P='OverlayPlugin._host._modules[debugview]'
rr('tab close','select e2e-g-ld2','setting views.compared.ghost on','tab views',errors_ok=True)
for w in ('FIGURE','MARKER'):
    b=rr('setting views.replay.ghost '+w,'set %s %s._page 1'%(e2e.PLUGIN,P),'wait 1',errors_ok=True); print([(x.lines,x.error) for x in b[:2]]); shot('rl-'+w,1920)
sheet('rl','rl-FIGURE','rl-MARKER',w=960)
