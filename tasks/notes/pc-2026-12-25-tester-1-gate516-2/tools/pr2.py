# pr2.py: one plain RESTART of e2e-g-cld; which of the 11 placed cannibals (by handle) are still live after moving, and where the added ones are
from c3 import *
def H():
    o={}
    for q in ('activeCannibals','activeCaveCannibals'):
        hs=re.findall(r'(#-?\d+) ',' '.join(rr('get %s MutantControler.%s'%(W,q),errors_ok=True)[0].lines))
        for h,x in zip(hs,many(['get %s Transform.position'%h for h in hs])):
            try: o[h]=tuple(round(c) for c in e2e.parse_vec(' '.join(x.lines)))
            except Exception: pass
    return o
foes(); rs('e2e-g-ax3',2); foes(); L=Log2(); rr('restart e2e-g-cld',timeout=60,errors_ok=True); time.sleep(1); a=H(); print('placed',len(a),a,'holding',f.holding(g)); rr('axis Vertical 1 0.15','wait 0.3','release all',errors_ok=True)
for s in (2,5):
    time.sleep(s); b=H(); p=g.pos(); print('  live',len(b),'of the placed still live',len(set(a)&set(b)),'moved m',[round(sum((u-v)**2 for u,v in zip(a[h],b[h]))**.5) for h in a if h in b],'| added',[(b[h],'%d m away'%(sum((u-v)**2 for u,v in zip(b[h],p))**.5)) for h in b if h not in a],flush=True)
for x in L.since(r'after the load: (enemies|held the)|xception|SetupHold'):
    if 'Bridge #' not in x: print('  LOG',re.sub(r'^\[[^]]*\] *','',x)[:700])
