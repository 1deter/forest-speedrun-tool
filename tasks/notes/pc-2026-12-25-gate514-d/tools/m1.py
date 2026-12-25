from pm import *
t=time.time(); M_='%s %s.'%(e2e.PLUGIN,RUN); IN=M_.replace('practicerun','inputs')
def G(q): return val(rr('get '+M_+q,errors_ok=True)[0])
def labels(tag):
    n=int(G('_labelCount') or 0); q=many(['get %s%s[%d]'%(M_,a,k) for k in range(n) for a in('_labelText','_boxShown','_boxX','_boxTop','_labelW','_labelH')])
    b=val(rr('get %sDrawnRect'%IN)[0]); v=[val(x) for x in q]; hud=[[val(x) for x in many(['get %s%s[%d]'%(M_,a,j) for a in('_hudX','_hudY','_hudW','_hudH')])] for j in range(4)]
    print(tag,'labels',[tuple(str(y).replace('\n',' / ') for y in v[k*6:k*6+6]) for k in range(n)],'overlay',b,'hud',hud); shot(tag); return [v[k*6:k*6+6] for k in range(n)]
old={k:val(rr('get %s%s.Value'%(IN,k))[0]) for k in('_xCfg','_yCfg')}; oi=G('_replayInputsCfg.Value')
rr('set %s_replayInputsCfg.Value true'%M_,errors_ok=True)
try:
    print('watch',watch('e2e-g-mk')); 
    if G('_clock.Paused')!='True': rr('call %s_clock.TogglePause'%M_,'wait .2',errors_ok=True)
    rr('call %s_clock.Seek 100'%M_,'call %s_clock.Seek -1.2'%M_,'call %sSetView Free'%M_,'wait 1',errors_ok=True); print('view',G('_camView'),G('_clock.T'))
    p=g.pos(); rr('wait .3'); l=labels('m-free')
    if not l or not any(x[1]=='True' for x in l):
        print('no label on screen: turn the camera'); 
        for _ in range(3):
            real('move',0.1,10,70,0,0.02); rr('wait .3'); l=labels('m-turn%d'%_)
            if any(x[1]=='True' for x in l): break
    s=[x for x in l if x[1]=='True']
    if s:
        x,y=float(s[0][2]),float(s[0][3]); u=float(val(rr('get static:UnityEngine.Screen height')[0]))/1080
        rr('set %s_xCfg.Value %.0f'%(IN,x/u-60),'set %s_yCfg.Value %.0f'%(IN,y/u-40),'wait .5',errors_ok=True); labels('m-over')
        rr('set %s_xCfg.Value %.0f'%(IN,40),'set %s_yCfg.Value 700'%IN,'wait .5',errors_ok=True); labels('m-away')
finally:
    rr(*['set %s%s.Value %s'%(IN,k,v) for k,v in old.items()],errors_ok=True); real('key',0.1,'01','0.06'); rr('wait 2',errors_ok=True); print('cam',G('_camOn')); labels('m-play'); rr('set %s_replayInputsCfg.Value %s'%(M_,oi),errors_ok=True)
print('took %.0f'%(time.time()-t))
