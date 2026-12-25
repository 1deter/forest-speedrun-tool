from lab import *
C='call %s '%ME
rr('restart e2e-g-own1','wait 2.5',errors_ok=True); print('hands',loghands())
eq(80); logs(2) if 0 else None
rr('restart e2e-g-suit','wait 2.5',errors_ok=True); go_flat(); logs(0); eq(80); print('cleared',loghands())
print(eq(143)); rr('set %s Stats.BatteryCharge 61'%ME,errors_ok=True); logs(2); rr('wait 0.6'); print('own logs',loghands())
round_trip('own2','e2e-g-arm',esc=True)
g.run('restart e2e-g-own1','wait 2.5',errors_ok=True); 
