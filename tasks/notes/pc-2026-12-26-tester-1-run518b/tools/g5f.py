# T-2602 step 5: Full load RESTART of a cave spot; at +15 s; then out and in again on foot through Cave 5's door
from g9in import *
S=startset('e2e-g-cvl'); L=Log2(); foes(); rs('e2e-g-cvl',1); foes(); move(.2); at=At(time.time()); at(3); look('+3',None,None,S); at(8); look('+8',None,None,S); at(15); c=look('+15',None,None,S,'g5f-15'); print('  captured',S); v=list(c.values())
if len(sys.argv)<2: at(28); v=list(look('+28',c,None,S).values())
print('  live',v); print('  pairs nearer than 1 m:',sum(dist(a,b)<1 for i,a in enumerate(v) for b in v[i+1:])); logs_(L)
if len(sys.argv)>1:
    L=Log2(); go_in(); time.sleep(1); look('door in +1'); time.sleep(8); look('door in +9'); go_out(284); time.sleep(3); look('out +3'); time.sleep(7); look('out +10',pic='g5f-out'); go_in(); time.sleep(10); look('in again +10',pic='g5f-in'); logs_(L); sheet('g5f','g5f-15','g5f-out','g5f-in',w=640)
