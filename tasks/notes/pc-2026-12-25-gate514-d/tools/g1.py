from g import *
# RESTART camp, WATCH arm in the wait, ESC at a delay; before / 4 s after
on(); L=Log2(); t=time.time()
for how in sys.argv[2:]:
    rr('restart e2e-g-camp','wait 2',errors_ok=True); a=full(); ask('watch e2e-g-arm')
    p=real('key',how,'01','0.06',bg=True); rr('wait 0.35','call %s %s.Enter false'%(e2e.PLUGIN,CL('commandline')),errors_ok=True); p.wait(); rr('wait 4',errors_ok=True)
    b=full(); print('esc',how,'before',a['hp'][:4],a['Stats.Health'],a['hold'],'after',b['hp'][:4],b['Stats.Health'],'hold',b['hold'],'scale',ts(),'cam',pr_('_camOn'),'near',[x[0] for x in cann()[:3]],'SAME' if all(a[k]==b[k] for k in a) else 'CHANGED '+str(diff(a,b)),flush=True)
shot(sys.argv[1]); logs_(L); print('took %.0f s'%(time.time()-t))
