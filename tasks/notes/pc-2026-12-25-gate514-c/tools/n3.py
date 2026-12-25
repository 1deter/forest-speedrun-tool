from k import *
god(); L=Log2(); T='get static:UnityEngine.Time realtimeSinceStartup'
Q=[T]+['get %s Inventory.Logs._logsHeld[%d].activeSelf'%(ME,i) for i in(0,1)]+['call %s Animator.GetBool logHeld'%ME]
def tr(n,a,b,want):
    rs(a,2.5)
    r=rr('restart '+b,*(Q*30),errors_ok=True)[1:]; t0=None; last=None; o=[]
    for i in range(0,len(r),4):
        v=[str(val(x)).replace('GetBool(String name) returned ','') for x in r[i:i+4]]; t0=t0 or float(v[0])
        if v[1:]!=last: o.append('%.2f %s'%(float(v[0])-t0,'/'.join(v[1:]))); last=v[1:]
    rr('wait 3.2',errors_ok=True); st('%s-%s'%(TAG,n)); print('   first frames (left/right model, pose):',' | '.join(o),flush=True)
TAG=sys.argv[1]
X={'2to0':('e2e-g-log2','e2e-g-ax3',0),'0to2':('e2e-g-ax3','e2e-g-log2',2),'2to2':('e2e-g-log2','e2e-g-log2',2),'1to2':('e2e-g-log1','e2e-g-log2',2),'2to1':('e2e-g-log2','e2e-g-log1',1)}
for n in sys.argv[2:]: tr(n,*X[n])
own_lines(L,r'carried before|xception|not restored')
if len(sys.argv)>3: sheet(TAG+'-3',*['%s-%s'%(TAG,n) for n in sys.argv[2:]])
