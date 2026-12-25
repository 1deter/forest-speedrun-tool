from g4 import *
def go(x): ask(x); rr('call %s %s.Enter false'%(e2e.PLUGIN,CL('commandline')),'wait .5','tab close',errors_ok=True)
def hit(n):
    a=val(rr('get %s Stats.Health'%ME)[0]); rr('call %s Stats.Hit 9 true Physical'%ME,'wait .3',errors_ok=True); print('  %-32s health %s -> %s at %s'%(n,a,val(rr('get %s Stats.Health'%ME)[0]),e2e.fmt(g.pos())),flush=True)
L=Log2(); t=time.time()
if sys.argv[1]=='title':
    on(); rr('restart e2e-g-camp','wait 1'); print('hold',f.holding(g)); e2e.to_title(ctx()); shot('g7-title'); e2e.load_slot(ctx(),5); on(); rr('set static:Cheats NoEnemies true','wait 1',errors_ok=True); hit('slot loaded from the title'); shot('g7-slot')
if sys.argv[1]=='seven':
    god(); rr('restart e2e-g-plain','wait 1.5',errors_ok=True); go_flat(); rr('set static:Cheats GodMode false',errors_ok=True); hit('before'); go('noclip'); shot('g7-nc'); hit('noclip on'); go('noclip'); hit('noclip off')
    print('watch',watch('e2e-g-arm')); hit('in the replay'); rr('wait 7.5'); print('cam',pr_('_camOn')); shot('g7-rep'); real('key',0.1,'01','0.06'); rr('wait 2'); print('cam',pr_('_camOn')); hit('after ESC'); shot('g7-after')
if sys.argv[1]=='water':
    god(); rr('restart e2e-g-plain','wait 1',errors_ok=True); go_flat(); rr('tp 620 36 -150 270','wait 3',errors_ok=True); A=['Stats.Health','Stats.AirBreathing.CurrentLungAir','Stats.AirBreathing.UseLungAir','FpCharacter.swimming','FpCharacter.Diving']
    r=lambda:[val(x) for x in many(['get %s %s'%(ME,k) for k in A])]
    print(r(),e2e.fmt(g.pos())); mkspot('e2e-g-uw',start='event first-input'); rr('set static:Cheats GodMode false','restart e2e-g-uw','wait 1',errors_ok=True); print('in the wait',r()); rr('wait 4'); print('4 s on',r()); shot('g7-uw'); space(); 
    for _ in range(6): rr('wait 4'); print('after Space',r(),flush=True)
    hit('Hit under water'); rr('restart e2e-g-uw','wait 1',errors_ok=True); print('RESTART again',r()); shot('g7-uw2')
logs_(L,r'Deaths:|own game is|: off - |xception|oclip'); print('took %.0f'%(time.time()-t))
