from lab import *
import subprocess, ctypes
from pathlib import Path
import sendinput as I
import lab as _l; pr=_l._load(Path(e2e.ROOT)/'scripts'/'play-round.py','pr')
FO=Path(r'C:\Users\user\AppData\Local\Temp\claude\s\826898758638\scratchpad\g\t\sl'); FO.mkdir(exist_ok=True)
R=pr.Round(g,e2e.Log(),FO,print,41); R.alone=True; R.step='x'
M=pr.load_file(pr.ROUNDS/'41_game_options.py','m41'); O=M.O
MD=M.mod(R,''); KEYS=[]; ROWS={}; RT_={}
def root_():
    if 'v' not in RT_: RT_['v']=(M.root(R),e2e.in_game(g))
    return RT_['v']
def keys():
    if not KEYS:
        n=int(g.get(O,'SliderCount')); KEYS.extend(val(x).strip('"') for x in many(['get %s Sliders[%d].Spec.Key'%(O,i) for i in range(n)]))
    return KEYS
def rv(b):
    m=re.search(r'returned "?([^"\r\n]*)"?','\n'.join(b.lines)); return m.group(1).strip() if m else '!'+str(b.error)
def state():
    K=keys(); pn=(val(rr('get "%s%sDisplay" GameObject.activeInHierarchy'%(root_()[0],M.ROOM),errors_ok=True)[0]),root_()[1])
    if pn not in ROWS:
        n=int(g.get(O,'Count')); ROWS[pn]=[i for i,b in enumerate(many(['call %s Shown %d'%(O,i) for i in range(n)])) if 'returned True' in '\n'.join(b.lines)]
    RW=ROWS[pn]
    c=['call %s SliderValue %d'%(O,i) for i in range(len(K))]+['call %s Index %d'%(O,i) for i in RW]
    pg=['get "%s%s%s" GameObject.activeInHierarchy'%(root_()[0],M.ROOM,f) for f,_ in M.TABS.values()]
    x=['get %s'%('%s _dd.IsOpen'%'').strip()] if 0 else ['get '+MD+'_dd.IsOpen','call '+MD+'SliderTyping','get '+MD+'_drag','get static:UnityEngine.Time timeScale','get %s MenuOpen'%O]
    b=many(c+pg+x); v=[rv(q) for q in b[:len(c)]]
    d={'s:'+k:round(float(v[i].split()[0]),3) for i,k in enumerate(K)}; d.update({'r:%d'%i:v[len(K)+j] for j,i in enumerate(RW)})
    r=b[len(c):]; d['page']=[t for t,q in zip(M.TABS,r[:4]) if val(q)=='True']; r=r[4:]
    d.update(list=val(r[0]),typing=rv(r[1]),drag=val(r[2]),time=val(r[3]),menu=val(r[4])); return d
def ch(a,b): return ['%s: %s -> %s'%(k,a[k],b.get(k)) for k in a if a[k]!=b.get(k)] or 'nothing changed'
def fr():
    for _ in range(12):
        if I.game_focused(): return
        I.bring_to_front(); time.sleep(.2)
    raise SystemExit('no focus')
def at(x,y): fr(); I.point_at(round(x),round(y)); time.sleep(.12)
def dn(): fr(); I.mouse(0,0,0,2); time.sleep(.08)
def up(): I.mouse(0,0,0,4); time.sleep(.15)
def click(x,y): at(x,y); dn(); up(); time.sleep(.3)
def key(sc,n=1):
    for _ in range(n): fr(); I.key(sc,False); time.sleep(.05); I.key(sc,True); time.sleep(.2)
UP,DN,LF,RT,ESC=0xE048,0xE050,0xE04B,0xE04D,1
def bars(page):
    f=M.pages(R).take(R,'bars-'+page,1); t=M.tracks(f); txt=[(x[0].text,x[0].ink) for x in f.texts()]; out=[]
    for x,y,w,h in t:
        cy=y+h/2; same=[(s,k) for s,k in txt if abs(k[1]+k[3]/2-cy)<14]
        num=[(s,k) for s,k in same if re.match(r'^\d+$',s) and x+w-5<k[0]<x+w+260]; lab=[(s,k) for s,k in same if k[0]<x and not re.match(r'^\d+$',s)]
        out.append(dict(x0=x,x1=x+w,y=cy,num=num[-1] if num else None,lab=lab[-1] if lab else None))
    return out
def page(p): M.open_options(R,p); rr('wait 0.3')
