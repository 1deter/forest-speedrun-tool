"""ar4.py <tag> <hold s...>: as ar2, W let go <hold> s after the press; log lines of the whole series at the end"""
from h import *
T="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"
Q=["get static:UnityEngine.Time timeScale","get %s._restartHold.Waiting"%T,"get %s._timer.Run.Elapsed"%T,"get player Transform.position"]
def st(): return [x[:40] for x in re.findall(r" = (.*?)  \(",R(Q))]
if __name__=="__main__":
    tag=sys.argv[1]; p=os.path.getsize(q.LOG); bad=0; t0=time.time(); c={"waits":0,"timed":0}
    for i,h in enumerate(map(float,sys.argv[2:])):
        R(["restart zzo","wait .7"]); dn("11"); t=time.perf_counter()
        while time.perf_counter()-t<h: time.sleep(.0005)
        up("11"); h2=time.perf_counter()-t; time.sleep(.3); a=st(); S("%s%d"%(tag,i),w=700,wait=.02); time.sleep(.3); b=st()
        w=a[0]=="0" and b[0]=="0" and a[1]==b[1]=="True" and a[2]==b[2]=="0" and a[3]==b[3]
        r=a[0]=="1" and a[1]=="False" and float(b[2])>float(a[2])>0
        k="waits" if w else "timed" if r else "ODD"; c[k]=c.get(k,0)+1; print("%.4f"%h2,k,a,b,flush=True)
    time.sleep(2); L=log(p,"hold ended|xception|\\[Error"); print(c,"%.0f s"%(time.time()-t0),"log:",{x:L.count(x) for x in set(L)})
