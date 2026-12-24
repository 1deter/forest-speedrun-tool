from h import *; from fin import fin
for k in (1,2):
    p=os.path.getsize(q.LOG); R(["newrun e2e-new-game"],60); t0=time.time()
    while time.time()-t0<60 and not log(p,"Replay runner: ready"): time.sleep(.3)
    print(k,"%.0f s"%(time.time()-t0),[x[:200] for x in log(p,"Replay runner")]); 
    while time.time()-t0<70 and not log(p,"clock started"): time.sleep(.3)
    time.sleep(1); fin()
