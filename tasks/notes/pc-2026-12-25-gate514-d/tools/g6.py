from g4 import *
# step 5: a state captured at 40 health
god(); H=lambda:[val(x) for x in many(['get %s Stats.%s'%(ME,k) for k in('Health','HealthTarget','Energy')])]
L=Log2(); t=time.time()
rr('restart e2e-g-plain','wait 1.5',errors_ok=True); go_flat(); rr('set static:Cheats GodMode false','set %s Stats.Health 40'%ME,'set %s Stats.HealthTarget 40'%ME,'wait .5',errors_ok=True); print('at capture',H())
mkspot('e2e-g-h40',start='event first-input')
rr('set %s Stats.Health 100'%ME,'set %s Stats.HealthTarget 100'%ME,'wait .3',errors_ok=True); print('before RESTART',H())
for k in range(3):
    b=rr('restart e2e-g-h40',*['get %s Stats.Health'%ME]*60,errors_ok=True); v=[str(val(x)) for x in b[1:]]; rr('wait 2'); a=H(); shot('g6-%d'%k) if k==0 else 0
    space(); rr('wait .3'); c=H(); rr('wait 2.5'); d=H(); print('RESTART',k+1,'each frame',sorted(set(v)),'in the wait',a,'after Space',c,'2.5 s on',d,'hold',f.holding(g)); rr('call %s Stats.Hit 9 true Physical'%ME,'wait .3',errors_ok=True); print('  Hit 9 ->',H())
shot('g6-end'); logs_(L,r'Deaths:|xception'); print('took %.0f'%(time.time()-t))
