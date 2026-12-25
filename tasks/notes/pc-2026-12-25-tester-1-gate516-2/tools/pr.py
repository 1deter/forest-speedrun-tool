# pr.py <n>: plain RESTART (Full load) of e2e-g-cld, enemies on; live cannibals against the captured ones
from c3 import *
raw=open(e2e.CONFIG/'savestates'/'segments'/'e2e-g-cld.fosave','rb').read().decode('latin1')
ln=re.search(r'(?m)^enemies = (.*)$',raw).group(1); CAP=[(x.split('@')[0],tuple(float(q) for q in x.split('@')[1].split('/')[0].split(','))) for x in ln.split(';') if '@' in x]
print('captured',len(CAP),[(a,tuple(round(c) for c in p)) for a,p in CAP])
def cmp_(tag,pic=None):
    c=cann(); left=[p for d,p in c]; off=[]
    for a,p in CAP:
        if not left: off.append('MISSING'); continue
        q=min(left,key=lambda q:sum((u-v)**2 for u,v in zip(p,q))); left.remove(q); off.append(round(sum((u-v)**2 for u,v in zip(p,q))**.5,1))
    print(' ',tag,'live',len(c),'holding',f.holding(g),'player',e2e.fmt(g.pos()),'| each captured one is off by m:',off,'| extra',[tuple(round(v) for v in q) for q in left],flush=True)
    if pic: shot(pic)
for k in range(int(sys.argv[1])):
    print('== try',k+1); foes(); rs('e2e-g-ax3',2); foes(); cmp_('before'); L=Log2()
    rr('restart e2e-g-cld',timeout=60,errors_ok=True); print('  NoEnemies',val(rr('get static:Cheats NoEnemies')[0])); cmp_('+0','pr%d-0'%k); time.sleep(3); cmp_('+3 s'); rr('axis Vertical 1 0.15','wait 0.3','release all',errors_ok=True); time.sleep(3); cmp_('moved +3','pr%d-m'%k); time.sleep(5); cmp_('moved +8','pr%d-m8'%k)
    for x in L.since(r'after the load|xception|SetupHold|enemies'):
        if 'Bridge #' not in x: print('  LOG',re.sub(r'^\[[^]]*\] *','',x)[:300])
n=[ 'pr%d-%s'%(k,q) for k in range(int(sys.argv[1])) for q in('0','m')]; sheet('pr',*n,w=800)
