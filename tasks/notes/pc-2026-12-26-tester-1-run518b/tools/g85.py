# step 5: in the cave for under 30 s, surface start. g85.py <esc> [seconds after ESC to leave the cave]
from g8 import *
d=sys.argv[1]; out=float(sys.argv[2]) if len(sys.argv)>2 else None; tag='g85-%s'%(sys.argv[2] if out else 'in'); S=startset('e2e-g-cld')
print('== ESC at',d,'out',out); foes(); rs('e2e-g-camp',2.5); foes(); move(); rr('tp -554.06 -2.74 843.82 270','wait 1.5',errors_ok=True); T0=time.time(); L=Log2(); b=look('before',start=S); P=list(b.values()); print('  in the cave for about %.0f s'%(time.time()-T0+1.5))
T=esc_watch('e2e-g-cld',d,L); at=At(T); at(3); c=look('+3',None,P,S,tag+'-3'); move(.2); own=lambda n: look(n,c,P,S)
if out is None:
    at(12); own('+12'); at(25); own('+25'); at(38); own('+38')
else:
    at(out); rr('tp 428 79 -4 270','wait 0.3',errors_ok=True); at=At(time.time()); at(2); own('out +2'); at(10); own('out +10')
logs_(L)
