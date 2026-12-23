"""lh2.py <spot> <n>: Full load restarts; a grab stream; after the wait begins shot; log times"""
from gcur import *
sp,n=sys.argv[1],int(sys.argv[2]); N=[]
TS="static:UnityEngine.Time timeScale"
for k in range(n):
    R(["select "+sp]); p=pos=os.path.getsize(q.LOG); t0=time.time()
    try: R(["restart "+sp],60)
    except SystemExit as e: print("restart",str(e)[:100])
    while not log(p,"world waits|equipped again") and time.time()-t0<22: time.sleep(.2)
    t1=time.time(); a=[]
    while time.time()-t1<9:
        v=G(TS); a.append((round(time.time()-t1,1),v))
        if v=='0': break
        time.sleep(.1)
    a=a[-1]; time.sleep(.6); nm="%s_%d"%(sp,k); S(nm,w=960,wait=0); N.append(nm); time.sleep(1.5); S(nm+"b",w=960,wait=0); N.append(nm+"b")
    print(k,"%.1f s to the line, timeScale"%(t1-t0),a,"held",re.findall(r"\] (\d+)",R([q.HELD])))
    print("\n".join("  "+x[:330] for x in log(p,"equipped again|in game after|xception|world waits")))
    key("11",.2); time.sleep(.3); S(nm+"m",w=960,wait=0); N.append(nm+"m")
subprocess.run([sys.executable,"sh.py",sp,"3","420"]+N)
