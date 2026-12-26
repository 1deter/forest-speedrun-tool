# step 6: cave player, cave start. g86.py <own> <esc> <wait> : ESC <esc> s after Enter (about 7.5 = 1 s of replay)
from g8 import *
own,d,w=sys.argv[1],sys.argv[2],float(sys.argv[3]); tag='g86-%s-%s'%(own[6:],d); S=startset('e2e-g-cvl')
print('== %s for %s s, WATCH e2e-g-cvl, ESC at %s'%(own,w,d),flush=True); foes()
if own=='door':
    from g9in import *
    rs('e2e-g-ax3',2); go_in(); time.sleep(w)
else: rs(own,2.5); foes(); move(.2); time.sleep(w)
L=Log2(); it=items(); b=look('before',start=S,pic=tag+'-0'); P=list(b.values())
T=esc_watch('e2e-g-cvl',d,L); at=At(T); at(1); 
at(3); c=look('+3',None,P,S,tag+'-3'); move(.2); at(10); e=look('+10',c,P,S,tag+'-10'); at(20); look('+20',c,P,S); print('  bag',idiff(it,items())); logs_(L); sheet(tag,tag+'-0',tag+'-3',tag+'-10',w=640)
