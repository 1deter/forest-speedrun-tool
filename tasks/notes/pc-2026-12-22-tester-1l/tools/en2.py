from wt import *
import subprocess; ns=[]
def s(n): S(n,w=960,wait=.05); ns.append(n)
RES(1920,1080); R(["tab practice","wait .6"]); ck(117,110); time.sleep(1.5); s("e0"); 
key(F2); time.sleep(.6); print("closed",OPEN()); p=pos(); key(F2); time.sleep(.8); s("e1"); key(ENT); time.sleep(1.5); s("e2")
print("\n".join(x[:200] for x in log(p,"ForestOverlay\](?! Bridge)")[-8:]))
subprocess.run([sys.executable,"sh.py","e_all","2","760"]+ns)
