from w132 import *
al=[]
if OPEN()=="True": key(F2); time.sleep(.6)
for v,k in (("inv","0F"),):
    p=pos(); key(k); time.sleep(1.8); info(v+" view"); R(["tab developer","wait .5"]); n="rw-%s0"%v; S(n,w=960,wait=.05); al.append(n)
    ck(824,418); time.sleep(2); info("watching"); n="rw-%s1"%v; S(n,w=960,wait=.05); al.append(n); key(ESC); time.sleep(2); info("ended"); 
    if OPEN()=="True": key(ESC); time.sleep(.8); info("closed")
    n="rw-%s2"%v; S(n,w=960,wait=.05); al.append(n); L(p,"|closed the|hands")
subprocess.run([sys.executable,"sh.py","rw_all","3","560"]+al)
