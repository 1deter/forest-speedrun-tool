from en0 import *
TS="static:UnityEngine.Time timeScale"; KU=lambda c:I.key(int(c,16),True); KD=lambda c:I.key(int(c,16),False); O=[]
for c in("11","39"):
    for ms in (0,30,60,120):
        p=won("zzfr"); front(); KD(c); time.sleep(.3); t0=time.time(); KD(ESC); time.sleep(ms/1000.); KU(c); t1=time.time(); time.sleep(.04); KU(ESC); time.sleep(1.1)
        l=log(p,"hold ended \(Input"); O.append((c,ms,"%.0f"%((t1-t0)*1000),"scale",G(TS),"ended" if l else "waits",P())); print(O[-1],flush=True)
        if not l: key(c,.1); time.sleep(.4); print("   tap: scale",G(TS))
