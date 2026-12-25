# sl2.py title|pause list|keys|vol
from sl import *
W,T=sys.argv[1:3]
if W=='pause' and not e2e.in_game(g): e2e.load_slot(ctx(),5); rr('set static:Cheats GodMode true')
R.window(1920,1080); R._undo=[]
def setv(k,v): rr('call %s SetSlider %d %.4f test'%(O,keys().index(k),v),'wait 0.2',errors_ok=True)
def sv(k): return float(rv(rr('call %s SliderValue %d'%(O,keys().index(k)))[0]).split()[0])
ST=int(val(rr('get %s SliderTarget'%O)[0]))
def lit():
    t=int(rv(rr('call %s KeyTarget'%O)[0])); return keys()[t-ST] if ST<=t<ST+len(keys()) else (rv(rr('call %s Name %d'%(O,t))[0]) if t>=0 else t)
s0=json.load(open('sl/start.json'))
def back(*k): [setv(q,s0['s:'+q]) for q in k]
if T=='list':
    page('display'); b=bars('display'); a=state(); i=M.row(R,'Resolution'); setv('Fov',.5); a=state(); M.open_list(R,i); shot('sl2-list'); o=[M.of(R,'_dd._pick.Count'),M.of(R,'_dd._pick.ShownRows')]
    x=(b[0]['x0']+b[0]['x1'])/2; at(x,b[0]['y']); time.sleep(.2); shot('sl2-hover'); dn(); up(); time.sleep(1.5); c=state(); print('RESOLUTION list open over FIELD OF VIEW',o,'press at the slider middle:',ch(a,c),'screen',[g.get('static:UnityEngine.Screen',q) for q in('width','height')]); shot('sl2-after')
    rr('call static:UnityEngine.Screen SetResolution 1920 1080 false','wait 2'); page('display'); back('Fov'); print('after',ch(a,state()))
if T=='keys':
    PG={'display':['Fov','Brightness World And Day','Brightness Caves And Night','Contrast'],'controls':['Mouse X Sensitivity','Mouse Y Sensitivity','Mouse SMOOTHING'],'gameplay':['VolumeMusic']}
    for p,K in PG.items():
        page(p); at(1500,900); B=bars(p)
        for k in K: setv(k,.5)
        print(p); path=[]; seen={}
        for _ in range(13):
            key(DN); l=lit(); path.append(l)
            if l in K and l not in seen:
                v=[sv(l)]; 
                for q in(RT,RT,LF,LF,LF): key(q); v.append(round(sv(l),4))
                seen[l]=v; print('  by Down',l,v,'still on',lit(),flush=True); len(seen)==1 and shot('sl2-key-%s-%s'%(W,p))
            if len(seen)==len(K): break
        print('  Down goes',path); up_=[]
        for _ in range(4): key(UP); up_.append(lit())
        print('  Up goes',up_)
        k=K[-1]; b=B[len(K)-1] if p!='gameplay' else [q for q in B if abs(q['y']-618)<9][0]
        click((b['x0']+b['x1'])/2,b['y']); v=[round(sv(k),4)]
        for q in(RT,RT,LF): key(q); v.append(round(sv(k),4))
        key(UP); u=lit(); key(DN); print('  after a click on',k,v,'Up ->',u,'Down ->',lit()); back(*K); print('  other values',[x for x in ch(s0,state()) if x.startswith('s:')])
if T=='vol':
    page('gameplay'); B=bars('gameplay'); b=[q for q in B if abs(q['y']-618)<9][0]; k='VolumeMusic'
    for rnd in(1,2):
        out=[]
        for f in(.5,.02,.98): click(b['x0']+(b['x1']-b['x0'])*f,b['y']); out.append(round(sv(k),3))
        m=(b['x0']+b['x1'])/2; click(m,b['y']); at(m,b['y']); dn(); at(m+40,b['y']); d=[round(sv(k),2)]; at(b['x1']+80,b['y']+40); d.append(round(sv(k),2)); up(); at(b['x0'],b['y']); time.sleep(.3); d.append(round(sv(k),2)); key(LF); d.append(round(sv(k),3)); print('round',rnd,'clicks',out,'drag',d); 
        if rnd==1: M.shut(R); M.open_options(R,'gameplay'); time.sleep(.5)
    shot('sl2-vol-%s'%W); back(k); print('values',[x for x in ch(s0,state()) if x.startswith('s:')])
