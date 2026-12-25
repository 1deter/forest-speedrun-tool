# step 10: spots timed by a log count / a log change
from q import *
god(); R='OverlayPlugin._host._modules[runtimer].Run.Recorder.'
S={'e2e-g-i1':('item 78 change',''),'e2e-g-i2':('item 78 >= 2',''),'e2e-g-i3':('event first-input','check    = item 78 change\nsplit    = Log\n')}
import shutil
for s in S: shutil.copyfile(e2e.CONFIG/'savestates'/'segments'/'e2e-g-log2.fosave',e2e.CONFIG/'savestates'/'segments'/(s+'.fosave'))
e2e.segments(ctx(),''.join(f.spot(s,f.X,f.Y+.1,f.Z,start=a,more=m) for s,(a,m) in S.items())); rr('wait 1')
for s in ['e2e-g-i1']:
    for how in ('land','swim'):
        rs('e2e-g-ax3',2)
        if how=='swim': swim()
        L=Log2(); rr('restart '+s,'wait 4',timeout=60,errors_ok=True); b=many(['get %s %sState'%(e2e.PLUGIN,R),'get %s %sSplits.Count'%(e2e.PLUGIN,R)]); print(s,S[s][0],how,'state',[val(x) for x in b],'holding',f.holding(g),loghands())
        if s=='e2e-g-i3':
            rr('axis Vertical 1 0.5','wait 1.2','release all',errors_ok=True); print('   after the first move',[val(x) for x in many(['get %s %sState'%(e2e.PLUGIN,R),'get %s %sSplits.Count'%(e2e.PLUGIN,R)])],e2e.fmt(g.pos()))
        for x in L.since(r'[Ss]plit|started|Run |clock|armed|Segments:|xception'):
            if 'Bridge #' not in x: print('  LOG',re.sub(r'^\[[^]]*\] *','',x)[:200])
        rr('call %s OverlayPlugin._host._modules[runtimer].AbortRun'%e2e.PLUGIN,errors_ok=True)
