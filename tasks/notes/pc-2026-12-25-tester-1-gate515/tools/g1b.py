from q import *
god(); rs('e2e-g-log1',4); base=items()
rs('e2e-g-ax3',2); swim(); L=Log2(); rs('e2e-g-log1',5); st('g1b-one'); print('  bag:',idiff(base,items()),'| ground',len(ground())); held(L)
rs('e2e-g-log2',3); b2=items(); mkspot('e2e-g-fm2',start='event first-input')
rs('e2e-g-ax3',2)
for d in (38.6,37.5,36.5):
    rr('tp 620 %s -150 270'%d,'wait 1.2',errors_ok=True); v=[str(val(x)) for x in many(['get %s FpCharacter.%s'%(ME,q) for q in('swimming','Diving')])]; print(d,v,e2e.fmt(g.pos()))
    if v[1]=='True': break
L=Log2(); shot('g1b-under'); rs('e2e-g-log2',5); st('g1b-from-under'); print('  bag:',idiff(b2,items()),'| ground',len(ground())); held(L)
sheet('g1b','g1-land','g1-swim1','g1b-one','g1b-from-under')
