"""nr1.py: official new-game run (run file alone), waits for the clock"""
from h import *
p=os.path.getsize(q.LOG); print(R(["newrun e2e-new-game"],60)[-160:]); t0=time.time()
while time.time()-t0<100:
    l=log(p,r"attempt \d+ started|refused|clock started|Run mode: .*start")
    if any("started" in x or "refused" in x for x in l): break
    time.sleep(.5)
print("%.0f s"%(time.time()-t0),"\n".join(l)); time.sleep(1); S("nr",None,700)
print("\n".join(log(p,"Replay runner|Screen effects|Held lights|Body look")))
