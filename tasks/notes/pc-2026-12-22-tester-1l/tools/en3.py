from wt import *
import subprocess; ns=[]
def s(n): S(n,w=960,wait=.05); ns.append(n)
if OPEN()!="True": key(F2); time.sleep(.6)
for l,y in(("rival",177),("own",159)):
    ck(75,y); time.sleep(.8); key(F2); time.sleep(.6); print(l,"open",OPEN()); p=pos(); key(F2); time.sleep(.8); s(l+"1"); key(ENT); time.sleep(1.5); s(l+"2")
    print("\n".join(x[:200] for x in log(p,"^(?!Bridge)")[-6:]))
subprocess.run([sys.executable,"sh.py","e_all","2","760"]+ns)
