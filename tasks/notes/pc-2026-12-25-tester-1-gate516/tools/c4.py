# T-2515 step 4: own game in a cave, surface start with cannibals, ESC in the load; every live cannibal's place until 30 s after
from c3 import *
def places(tag):
    c=cann(); a=sorted(p for d,p in c); print('%-8s cave %s live %d (cave list %s) timeScale %s'%(tag,val(rr('get %s IsInCaves'%ME)[0]),len(c),val(rr('get %s MutantControler.activeCaveCannibals.Count'%W)[0]),val(rr('get static:UnityEngine.Time timeScale')[0])),' '.join('%d,%d,%d'%p for p in a),flush=True); return a
def lights(): return [val(x) for x in many(['get static:UnityEngine.RenderSettings ambientIntensity','get static:UnityEngine.RenderSettings fogDensity'])]
own,start,d=sys.argv[1],sys.argv[2],float(sys.argv[3]); run_on=len(sys.argv)<5
tag='c4-%s-%s-%s'%(own[6:],start[6:],sys.argv[3])
foes(); rs(own,4.5); 
if f.holding(g): rr('axis Vertical 1 0.1','wait 0.2','release all',errors_ok=True)
time.sleep(1); L=Log2(); it=items(); places('before'); print(e2e.fmt(g.pos()),lights()); shot(tag+'-0')
ask('watch '+start); p=real('key',d,'01','0.06',bg=True); rr('call %s %s.Enter false'%(e2e.PLUGIN,CL('commandline')),errors_ok=True); p.wait()
e=time.time()+14
while time.time()<e and 'own game is back' not in L.l.since(L.m): time.sleep(.15)
T=time.time(); at=lambda s: time.sleep(max(0,T+s-time.time()))
places('+0.5'); at(3); places('+3'); shot(tag+'-3'); print(e2e.fmt(g.pos()),lights())
if f.holding(g): rr('axis Vertical 1 0.1','wait 0.2','release all',errors_ok=True)
at(10); places('+10'); shot(tag+'-10'); print('  bag',idiff(it,items()),'camOn',pr_('_camOn'))
if run_on:
    for s in (17,24): at(s); a=places('+%d'%s)
else:
    at(12); rr('tp 428 79 -4 270','wait 0.3',errors_ok=True); places('out'); at(17); places('out+5'); at(23); places('out+10'); shot(tag+'-out')
for x in L.since(r'enemies|held the player|own game is back|xception|SetupHold|cancelled while|START STATE|cave famil|in game after'):
    if 'Bridge #' not in x: print('  LOG',re.sub(r'^\[[^]]*\] *','',x)[:230])
sheet(tag,tag+'-0',tag+'-3',tag+'-10',w=640)
