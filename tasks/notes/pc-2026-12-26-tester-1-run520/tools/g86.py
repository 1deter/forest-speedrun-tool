# step 6: cave player, cave start. g86.py <own> <esc> <wait> : ESC <esc> s after Enter (about 7.5 = 1 s of replay)
from g8 import *
own,d,w=sys.argv[1],sys.argv[2],float(sys.argv[3]); tag='g86-%s-%s'%(own[6:],d); S=startset('e2e-g-cvl')
print('== %s for %s s, WATCH e2e-g-cvl, ESC at %s'%(own,w,d),flush=True); foes()
if own=='door':
    from g9in import *
    rs('e2e-g-ax3',2); go_in(); time.sleep(w)
else:
    if os.environ.get('CAMP'): rs('e2e-g-camp',1.5); foes(); move(.2)
    rs(own,1.5); foes(); move(.2); time.sleep(w)
L=Log2(); it=items(); b=look('before',start=S,pic=tag+'-0'); P=list(b.values())
def deep():
    rr('tp '+sys.argv[4].replace(',',' ')+' 270','wait 1',errors_ok=True); d=live(); look('deep +1',c,P); time.sleep(10); q=look('deep +10',c,P,None,tag+'-deep'); print('  new ones deeper',len(set(q)-set(c)))
T=esc_watch('e2e-g-cvl',d,L); at=At(T); at(1); 
at(3); c=look('+3',None,P,S,tag+'-3'); move(.2); at(5); look('+5',c,P,S); at(10); e=look('+10',c,P,S,tag+'-10'); (at(20),look('+20',c,P,S)) if own!='door' else 0; print('  bag',idiff(it,items())); logs_(L); deep() if len(sys.argv)>4 else None; sheet(tag,tag+'-0',tag+'-3',tag+'-10',w=640)
