from pm import *
P=e2e.PLUGIN; god(); go_flat()
def chk(names,end):
    l=['split    = '+end]
    for i,n in enumerate(names): l+=['check    = box %.1f %.2f %.2f 0.2 20 20'%(647-4*i,f.Y,f.Z),'split    = '+n]
    return '\n'.join(l)
S={'e2e-g-sp1':chk(['Rope','Water'],'Keycard'),'e2e-g-sp2':chk(['Rope down past the first camp of cannibals','Water passage under the collapsed bridge'],'Keycard at the end of the long hall')}
e2e.segments(ctx(),''.join(f.spot(s,f.X,f.Y+.1,f.Z,more=m) for s,m in S.items())); rr('wait 1')
for s in S:
    for k in range(2):
        rf=e2e.CONFIG/'runs'/s; n=len(list(rf.glob('*.run'))) if rf.exists() else 0
        rr('tab close','select '+s,'restart '+s,'wait 0.5','axis Vertical 1 3','wait 3.2','release all',timeout=60,errors_ok=True)
        e=time.time()+8
        while time.time()<e and not(rf.exists() and len(list(rf.glob('*.run')))>n): time.sleep(.2)
    print(s,[p.name for p in rf.glob('*')] if rf.exists() else None)
