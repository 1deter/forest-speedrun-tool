# T-2515 step 3: enemies on, WATCH a Full load start, ESC in the load: the live cannibals before, 3 and 10 s after
from q import *
W='static:TheForest.Utils.Scene'
def cann(r=70):
    hs=[]
    for q in ('activeCannibals','activeCaveCannibals'):
        for x in re.findall(r'(#-?\d+) ',' '.join(rr('get %s MutantControler.%s'%(W,q),errors_ok=True)[0].lines)):
            if x not in hs: hs.append(x)
    p=g.pos(); out=[]
    for h,x in zip(hs,many(['get %s Transform.position'%h for h in hs])):
        try: q=e2e.parse_vec(' '.join(x.lines)); out.append((round(sum((a-b)**2 for a,b in zip(p,q))**.5,1),tuple(round(c,1) for c in q)))
        except Exception: pass
    return sorted(out)
def bodies():
    b=rr('type mutantScriptSetup all max=80',errors_ok=True)[0]
    return len([l for l in b.lines if re.match(r'\s*#',l)]), re.findall(r'\d+ object\(s\)',' '.join(b.lines))
def show(tag,pic=None):
    c=cann(); print('cave',val(rr('get %s IsInCaves'%ME)[0]),end=' '); print('%-9s live %d (cave list %s), bodies %s, player %s, timeScale %s'%(tag,len(c),val(rr('get %s MutantControler.activeCaveCannibals.Count'%W)[0]),bodies(),e2e.fmt(g.pos()),val(rr('get static:UnityEngine.Time timeScale')[0])),[(d,p) for d,p in c[:8]],flush=True)
    if pic: shot(pic)
    return c
def foes(): rr('set static:Cheats GodMode true','set static:Cheats NoEnemies false',errors_ok=True)
def esc_try(own,start,d,tag,wait=2):
    foes(); rs(own,wait); rr('axis Vertical 1 0.15','wait 0.3','release all',errors_ok=True) if RUNW else None; L=Log2(); it=items(); b0=show('before',tag+'-0')
    ask('watch '+start); p=real('key',d,'01','0.06',bg=True); rr('call %s %s.Enter false'%(e2e.PLUGIN,CL('commandline')),errors_ok=True); p.wait()
    e=time.time()+14
    while time.time()<e:
        if any('own game is back' in x for x in L.l.since(L.m).splitlines()): break
        time.sleep(.15)
    time.sleep(3); show('+3 s',tag+'-3'); rr('axis Vertical 1 0.15','wait 0.3','release all',errors_ok=True); time.sleep(6); show('+10 s',tag+'-10'); print('  camOn',pr_('_camOn'),'bag',idiff(it,items()))
    for x in L.since(r'enemies|held the player|own game is back|xception|SetupHold|cancelled|START STATE|in game after'):
        if 'Bridge #' not in x: print('  LOG',re.sub(r'^\[[^]]*\] *','',x)[:260])
    sheet(tag,tag+'-0',tag+'-3',tag+'-10',w=640)
RUNW=True
if __name__=='__main__':
    for k,d in enumerate(sys.argv[3:]): print('== ESC at',d,flush=True); esc_try(sys.argv[1],sys.argv[2],float(d),'c3-%s-%s-%s'%(sys.argv[1][6:],sys.argv[2][6:],d))
