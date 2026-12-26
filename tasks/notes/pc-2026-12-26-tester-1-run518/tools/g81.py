# step 1: surface player, cave start. g81.py still|run <own> <start> <esc>[:seconds of replay] ...
from g8 import *
mode,own,start=sys.argv[1:4]
for k,d in enumerate(sys.argv[4:]):
    print('== %s (%s), WATCH %s, ESC at %s'%(own,mode,start,d),flush=True); tag='g81%s-%s-%d'%(mode[0],d.replace('.','_'),k)
    foes(); rs(own,2.5); foes()
    if mode=='run': move(); time.sleep(1)
    L=Log2(); it=items(); S=startset(start); b=look('before',start=S,pic=tag+'-0'); P=list(b.values())
    T=esc_watch(start,d,L); at=At(T); at(3); c=look('+3',None,P,S,tag+'-3'); move(); at=At(time.time())
    at(10); look('moved +10',c,None,S,tag+'-10'); at(20); e=look('moved +20',c,None,S,tag+'-20'); p=g.pos(); print('  not of the 11: nearest',sorted(round(dist(e[h],p)) for h in e if h not in c)[:9],'| bag',idiff(it,items()),'camOn',pr_('_camOn')); logs_(L)
    sheet(tag,*[tag+'-'+x for x in('0','3','10','20')],w=640)
