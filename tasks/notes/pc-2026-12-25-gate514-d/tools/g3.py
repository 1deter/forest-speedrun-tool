from g import *
P=['get %s Stats.CurrentArmorHP[%d]'%(ME,i) for i in range(4)]+['get %s Stats.Health'%ME]
def hp(): return ' '.join(str(val(x)) for x in many(P))
def st(n): print('  %-34s %s | hold %s scale %s near %s'%(n,hp(),f.holding(g),ts(),[x[0] for x in cann()[:3]]),flush=True)
def dmg(L): 
    x=[y for y in L.since(r'Deaths:|eep loaded|estart of|Restart|xception') if 'Bridge #' not in y]
    for y in x: print('  LOG',re.sub(r'^\[Info\s*:\s*[^\]]*\]\s*','',y)[:170])
def f7(n):
    for _ in range(n): real('key',0.1,'41','0.06')
if __name__=='__main__':
    T,w=sys.argv[1:3]; on(); L=Log2(); t=time.time()
    if w=='make':
        s=e2e.CONFIG/'savestates'/'segments'; txt=''
        for sid,st_,more in (('e2e-g-cns','event first-input',''),('e2e-g-ckl','event first-input','keep     = loaded'),('e2e-g-cfl','event first-input','restore  = load'),('e2e-g-czo','zone 535.13 60.46 21.67 2',''),('e2e-g-cbad','event first-input','')):
            if sid!='e2e-g-cns': shutil.copyfile(s/'e2e-g-camp.fosave',s/(sid+'.fosave'))
            e2e.segments(ctx(),f.spot(sid,535.13,60.46,21.67,yaw=180,start=st_,more=more))
    if w=='press':
        rr('restart e2e-g-camp','wait 1'); st('camp, wait'); f7(5); rr('wait 0.6'); st('after 5 presses of F7'); shot(T+'-press')
        rr('restart e2e-g-camp','wait 1'); real('key',0.1,'01','0.06'); rr('wait 1',errors_ok=True); print('view',val(rr('get %s Inventory.CurrentView'%ME)[0])); shot(T+'-pause'); real('key',0.1,'01','0.06'); rr('wait 1.5',errors_ok=True); print('view',val(rr('get %s Inventory.CurrentView'%ME)[0])); st('after the pause menu')
    if w in('cns','ckl'):
        sid='e2e-g-'+w; rr('restart e2e-g-camp','wait .5','axis Vertical 1 0.2','wait 1.0','release all',errors_ok=True)
        if w=='ckl': rr('restart '+sid,'wait 1','axis Vertical 1 0.2','wait 1.0','release all',errors_ok=True)
        for k in range(3):
            b=rr(*(P+['restart '+sid]+P*8),errors_ok=True); v=[str(val(x)) for x in b]; n=len(P)
            print(k+1,'read the frame before',' '.join(v[:n]),'| first after',' '.join(v[n+1:2*n+1]),'| 8th',' '.join(v[-n:]),b[n].error or b[n].lines[-1:]); rr('wait 1'); st('in the wait')
            f7(3 if k else 5); rr('wait .6'); st('after %d presses'%(3 if k else 5))
            if k==0:
                real('key',0.1,'01','0.06'); rr('wait .8',errors_ok=True); print('   view',val(rr('get %s Inventory.CurrentView'%ME)[0])); real('key',0.1,'01','0.06'); rr('wait 1',errors_ok=True); st('after the pause menu'); shot(T+'-'+w)
            if k<2: rr('axis Vertical 1 0.2','wait 0.8','release all',errors_ok=True); st('after some play')
    if w=='cfl':
        b=rr('restart e2e-g-cfl',timeout=50,errors_ok=True); print(b[0].error or b[0].lines[-1:]); rr('wait 3',errors_ok=True); st('Full load, wait'); shot(T+'-cfl')
    dmg(L); print('took %.0f'%(time.time()-t))
