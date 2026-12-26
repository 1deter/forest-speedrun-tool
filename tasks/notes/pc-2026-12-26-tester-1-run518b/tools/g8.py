# T-2518: live cannibals by handle and place, before WATCH and after ESC
from c3 import *
MC='%s MutantControler.'%W
def live(q='activeCannibals'):
    hs=list(dict.fromkeys(re.findall(r'(#-?\d+) ',' '.join(rr('get %s%s'%(MC,q),errors_ok=True)[0].lines)))); out={}
    for h,x in zip(hs,many(['get %s Transform.position'%h for h in hs]) if hs else []):
        try: out[h]=tuple(round(c,1) for c in e2e.parse_vec(' '.join(x.lines)))
        except Exception: pass
    return out
START=None
def startset(sid):
    raw=open(e2e.CONFIG/'savestates'/'segments'/(sid+'.fosave'),'rb').read().decode('latin1'); m=re.search(r'(?m)^enemies = (.*)$',raw)
    return [tuple(float(q) for q in x.split('@')[1].split('/')[0].split(',')) for x in m.group(1).split(';') if '@' in x] if m else []
def dist(a,b): return sum((u-v)**2 for u,v in zip(a,b))**.5
def look(tag,base=None,own=None,start=None,pic=None):
    c=live(); b=live('activeBabies'); p=g.pos()
    t='%-9s cave %s ts %s live %d (cave list %s) babies %d'%(tag,val(rr('get %s IsInCaves'%ME)[0]),val(rr('get static:UnityEngine.Time timeScale')[0]),len(c),val(rr('get %sactiveCaveCannibals.Count'%MC)[0]),len(b))
    if base is not None: t+=' | same objects %d of %d'%(len(set(c)&set(base)),len(base))
    def near(P,r=3):
        left=list(c.values()); n=0
        for q in P:
            if left:
                k=min(left,key=lambda z:dist(z,q))
                if dist(k,q)<r: left.remove(k); n+=1
        return n
    if own: t+=' | within 3 m of own places %d of %d'%(near(own),len(own))
    if start: t+=" | at the start's places %d of %d, within 60 m of one %d"%(near(start),len(start),sum(any(dist(z,q)<60 for q in start) for z in c.values()))
    t+=' | near ones %s'%sorted((round(dist(z,p)),z) for z in c.values() if dist(z,p)<150)
    print(t,'| player',e2e.fmt(p),'| nearest',sorted(round(dist(z,p)) for z in c.values())[:12],flush=True)
    if pic: shot(pic)
    return c
def esc_watch(start,d,L):
    ask('watch '+start); p=real('key',d,'01','0.06',bg=True); rr('call %s %s.Enter false'%(e2e.PLUGIN,CL('commandline')),errors_ok=True); p.wait(); e=time.time()+16
    while time.time()<e and 'own game is back' not in L.l.since(L.m): time.sleep(.15)
    ok='own game is back' in L.l.since(L.m); T=time.time(); print('  own game back:',ok,'view',val(rr('get %s Inventory.CurrentView'%ME)[0]),flush=True); return T
def move(s=.3): rr('axis Vertical 1 0.15','wait %s'%s,'release all',errors_ok=True)
def logs_(L):
    n=None
    for x in L.since(r'enemies|held the player|own game is back|xception|SetupHold|SetupWait|cancelled while|START STATE|cave famil|cave:|in game after|own game in a cave|family setup|sent away|rebuilt|not spawned|of another kind'):
        if 'Bridge #' in x: continue
        if 'own game is back' in x: n=0
        if n is not None and 'a family setup went through' in x: n+=1
        print('  LOG',re.sub(r'^\[[^]]*\] *','',x)[:900])
    print('  SETUPS after ESC:',n,flush=True)
class At:
    def __init__(s,T): s.T=T
    def __call__(s,n): time.sleep(max(0,s.T+n-time.time()))
