# step 3 (and 4): cave player, surface start. g83.py <own cave> <start> <esc> <wait in the cave before WATCH> [seconds after ESC to leave the cave by tp]
from g8 import *
own,start,d,w=sys.argv[1:5]; out=float(sys.argv[5]) if len(sys.argv)>5 else None; tag='g83-%s-%s-%s'%(d,w,sys.argv[5] if out else 'in')
print('== %s for %s s, WATCH %s, ESC at %s, out at %s'%(own,w,start,d,out),flush=True); foes(); rs(own,2.5); foes(); move(.2); T0=time.time(); look('cave +0'); time.sleep(max(0,float(w)-(time.time()-T0)-4)); S=startset(start)
L=Log2(); it=items(); b=look('before',start=S,pic=tag+'-0'); P=list(b.values()); print('  cave time before WATCH %.0f s'%(time.time()-T0))
T=esc_watch(start,d,L); at=At(T); at(2); move(.2); 
if out is None:
    at(5); look('+5',b,P,S,tag+'-5'); at(12); look('+12',b,P,S); at(31); look('+31',b,P,S,tag+'-31'); pics=['0','5','31']
else:
    at(5); look('+5',b,P,S,tag+'-5'); at(out); look('in +%d'%out,b,P,S); rr('tp 428 79 -4 270','wait 0.3',errors_ok=True); at=At(time.time()); at(2); look('out +2',b,P,S); at(10); look('out +10',b,P,S,tag+'-o10'); at(60 if len(sys.argv)<7 else float(sys.argv[6])); look('out end',b,P,S); pics=['0','5','o10']
print('  bag',idiff(it,items()),'camOn',pr_('_camOn')); logs_(L); sheet(tag,*[tag+'-'+x for x in pics],w=640)
