# step 6: first-move spots from the water, quick (fm2) and full (ld2); the first frames after the wait begins; Space, then a walk
from q import *
god(); R='OverlayPlugin._host._modules[runtimer].Run.'
def clock(): return [val(x) for x in many(['get %s %sRecorder.State'%(e2e.PLUGIN,R),'get static:UnityEngine.Time timeScale','get %s Inventory.Logs._logs'%ME,'get %s Animator.enabled'%ME])]
for sid in sys.argv[1:]:
    rs('e2e-g-ax3',2); swim(); L=Log2(); rr('restart '+sid,timeout=60,errors_ok=True); e=time.time()+20; seen=[]
    while not f.holding(g) and time.time()<e: seen.append(val(rr('get %s Inventory.Logs._logs'%ME,errors_ok=True)[0])); time.sleep(.05)
    print(sid,'logs before the hold',seen[-6:],'holding',f.holding(g),clock()); st('h6-%s-a'%sid); rr('wait 3',errors_ok=True); print('held 3 s later',f.holding(g),clock())
    p=g.pos(); real('key',0.1,'39','0.08'); rr('wait 0.3'); a=clock(); print('after Space: holding',f.holding(g),a); rr('axis Vertical 1 1.0','wait 1.3','release all',errors_ok=True); print('moved %.2f m'%(sum((x-y)**2 for x,y in zip(p,g.pos()))**.5)); st('h6-%s-b'%sid)
    held(L); rr('call %s OverlayPlugin._host._modules[runtimer].AbortRun'%e2e.PLUGIN,errors_ok=True)
sheet('h6',*['h6-%s-%s'%(s,k) for s in sys.argv[1:] for k in 'ab'],w=640)
