# d8.py land|swim: RESTART e2e-g-i1, wait 4 s (must stay armed), then drop one log with the game's own drop
from q import *
R='OverlayPlugin._host._modules[runtimer].Run.Recorder.'; how=sys.argv[1]
def s8(n): print('  %-10s'%n,'state',val(rr('get %s %sState'%(e2e.PLUGIN,R))[0]),'logs',loghands()[0],'ground',len(ground()),flush=True)
god(); rs('e2e-g-ax3',2)
if how=='swim': swim()
L=Log2(); rs('e2e-g-i1',4); s8('armed'); shot('d8-%s-0'%how); time.sleep(1.5); s8('+1.5 s')
rr('press Drop','wait 0.4',errors_ok=True) if len(sys.argv)<3 else rr('call %s Inventory.Logs.PutDown false true true null'%ME,'wait 0.4',errors_ok=True)
s8('dropped'); time.sleep(1); s8('+1 s'); shot('d8-%s-1'%how)
for x in L.since(r'Run |armed|Segments:|xception|clock'):
    if 'Bridge #' not in x: print('  LOG',re.sub(r'^\[[^]]*\] *','',x)[:220])
