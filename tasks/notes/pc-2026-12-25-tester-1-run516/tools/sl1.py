# sl1.py title|pause click|drag|press: the shut sliders by the real mouse
from sl import *
W,T=sys.argv[1:3]; KN={'display':['Fov','Brightness World And Day','Brightness Caves And Night','Contrast'],'controls':['Mouse X Sensitivity','Mouse Y Sensitivity','Mouse SMOOTHING']}
G={'Fov':'Fov','Brightness World And Day':'GammaWorldAndDay','Brightness Caves And Night':'GammaCavesAndNight','Contrast':'Contrast','Mouse X Sensitivity':'MouseSensitivityX','Mouse Y Sensitivity':'MouseSensitivityY','Mouse SMOOTHING':'MouseSmoothing'}
def setv(k,v): rr('call %s SetSlider %d %.4f test'%(O,keys().index(k),v),'wait 0.2',errors_ok=True)
def sv(k): return float(rv(rr('call %s SliderValue %d'%(O,keys().index(k)))[0]).split()[0])
def gv(k): return val(rr('get static:PlayerPreferences '+G[k])[0])
def num(p,i): b=bars(p)[i]; return b['num'] and b['num'][0]
if W=='pause' and not e2e.in_game(g): e2e.load_slot(ctx(),5); god=rr('set static:Cheats GodMode true')
R.window(1920,1080); R._undo=[]; bad=0
L=e2e.Log(); time.sleep(2); mk=L.mark()
def ok(what,good,more=''):
    global bad; bad+=not good; print('ok  ' if good else 'BAD ',what,more,flush=True)
for p in (sys.argv[3:] or KN):
    page(p); B=bars(p); K=KN[p]; ONLY=os.environ.get('ONLY','').split(','); assert len(B)==len(K),(p,len(B)); base=state(); own={k:sv(k) for k in K}
    try:
        if T=='click':
            for i,k in enumerate(K):
                b=B[i]; out=[]
                for f in (.5,0.0,1.0):
                    s0=state(); click(b['x0']+(b['x1']-b['x0'])*f+(1 if f==0 else -1 if f==1 else 0),b['y']); s1=state(); c=[x for x in ch(s0,s1) if not x.startswith('s:'+k)] if ch(s0,s1)!='nothing changed' else []
                    v=sv(k); n=num(p,i); w=60+35*f if k=='Fov' else 100*f; out.append((f,round(v,3),gv(k),n)); ok('%s %s at %.1f'%(W,k,f),abs(v-f)<.02 and n and abs(int(n)-w)<=1.5 and not c,str(out[-1])+(' ALSO %s'%c if c else ''))
            shot('sl-%s-click-%s'%(W,p))
        if T=='drag':
            for i,k in ((0,K[0]),(1,K[1])) if p=='display' else ((0,K[0]),):
                b=B[i]; x0,x1,y=b['x0'],b['x1'],b['y']; mid=(x0+x1)/2; setv(k,.5); s0=state()
                at(mid,y); dn(); v=[]
                for x in (mid+40,x1,x1+150,mid,x0,x0-150): at(x,y); rr('wait 0.1'); v.append(round(sv(k),2))
                at(x0-60,y+150); up(); a=sv(k); at(mid,y); time.sleep(.3); at(x1,y+3); time.sleep(.3); e=sv(k); s1=state()
                ok('%s %s drag'%(W,k),abs(v[1]-1)<.02 and v[2]==1 and abs(v[3]-.5)<.02 and v[4]<.02 and v[5]==0 and a==0 and e==0 and s1['drag']=='-1',str((v,a,e,[c for c in ch(s0,s1) if k not in c])))
                # let go outside the window
                setv(k,.5); at(mid,y); dn(); at(mid+30,y); rc=I.wintypes.RECT(); h=I._game_window(); I.user32.GetWindowRect(h,ctypes.byref(rc)); sw=I.user32.GetSystemMetrics(0); X=rc.right+60 if rc.right+60<sw else rc.left-60; I.user32.SetCursorPos(X,rc.top+500); time.sleep(.3); o=sv(k); I.mouse(0,0,0,4); time.sleep(.3)
                at(x0+20,y); time.sleep(.4); e=sv(k); at(x1-20,y); time.sleep(.4); e2=sv(k); ok('%s %s let go outside the window (x %d, window %d to %d)'%(W,k,X,rc.left,rc.right),abs(e-o)<.02 and e==e2 and state()['drag']=='-1',str((round(o,3),e,e2)))
                # ESC during a drag
                page(p); setv(k,.5); at(mid,y); dn(); at(mid+30,y); I.key(1,False); time.sleep(.05); I.key(1,True); time.sleep(.8); sh1=state(); at(x0+10,y); time.sleep(.3); I.mouse(0,0,0,4); time.sleep(.3); shot('sl-%s-escdrag-%d'%(W,i))
                M.shut(R) if M.is_open(R) else None; page(p); e=sv(k); at(x1-10,y); time.sleep(.4); at(x0+10,y); time.sleep(.4); ok('%s %s ESC in a drag'%(W,k),sv(k)==e and state()['drag']=='-1','after ESC menu %s page %s list %s; value %s then %s'%(sh1['menu'],sh1['page'],sh1['list'],round(e,3),round(sv(k),3)))
        if T=='press':
            for i,k in enumerate(K):
                if ONLY!=[''] and str(i) not in ONLY: continue
                b=B[i]; setv(k,.5); S0=state(); y=b['y']; nk=bars(p)[i]['num'][1]
                pts=[('label',150,y),('left of the track',b['x0']-30,y),('end',b['x1']-1,y),('8 right of the end',b['x1']+8,y),('gap',(b['x1']+nk[0])/2,y),('under the number',nk[0]+nk[2]/2,y+21),('over the number',nk[0]+nk[2]/2,y-21),('right of the number',nk[0]+nk[2]+14,y),('further right',nk[0]+nk[2]+60,y),('number',nk[0]+nk[2]/2,y)]
                for n,x,yy in pts:
                    s0=S0; click(x,yy); s1=state(); c=ch(s0,s1); own_='s:'+k; oth=[] if c=='nothing changed' else [q for q in c if not q.startswith(own_)]; mv=s1['s:'+k]; mv!=.5 and setv(k,.5)
                    if n=='number': g_=s1['typing']=='True' and oth==['typing: False -> True'] and abs(mv-.5)<.01
                    elif n=='end': g_=not oth and mv>.98
                    elif abs(x-nk[0]-nk[2]/2)<45 and oth==['typing: False -> True']: g_=abs(mv-.5)<.01; n+=' = its box, opens typing'
                    else: g_=not oth and (abs(mv-.5)<.01 or n in('8 right of the end',))
                    ok('%s %s press on %s (%d,%d)'%(W,k,n,x,yy),g_,'value .5 -> %s; else %s'%(mv,oth or 'nothing'))
                    if s1['typing']=='True': shot('sl-%s-num-%s-%d'%(W,p,i)) if i==0 else None; key(ESC); time.sleep(.3)
                    if not M.is_open(R) or state()['page']!=[p]: print('  !! page left'); shot('sl-left-%d'%i); page(p)
    finally:
        if not M.is_open(R) or state()['page']!=[p]: page(p)
        for k,v in own.items(): setv(k,v)
        print(p,'after, against before:',ch(base,state()))
x=L.since(mk); time.sleep(2.2); x=L.since(mk); print('bad',bad,'| pressed lines',len(re.findall(r"pressed on the overlay's track",x)),re.findall(r"OptionMenus: [^\r\n]*overlay's track\)",x)[:3],'| exceptions',len(re.findall('xception',x)))
