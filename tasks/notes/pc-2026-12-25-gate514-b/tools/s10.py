from lab import *
from pid import pids
how=sys.argv[1]
def files(): 
    d=os.path.dirname(SLOT); return {**sha(),'dirs':sorted(os.listdir(d))}
rr('restart e2e-g-ax3','wait 2.5',errors_ok=True)
h0=files(); p=pids(); print(how,'pid',p,h0)
print('replay',watch('e2e-g-suit')); rr('wait 0.7'); shot('s10-'+how); print('on',pr_('_camOn'))
if how=='quit':
    try: g.run('call static:UnityEngine.Application Quit',errors_ok=True,timeout=6)
    except Exception as e: print(str(e)[:80])
else: print(subprocess.run(['taskkill','/F','/PID',str(p[0])],capture_output=True,text=True).stdout)
e=time.time()+25
while pids() and time.time()<e: time.sleep(.5)
time.sleep(1); h1=files(); print('gone',not pids(),'same',h0==h1,'' if h0==h1 else h1)
