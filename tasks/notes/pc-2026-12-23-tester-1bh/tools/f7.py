"""f7.py: W held, F7, W let go d s after the key; then a W tap in each waiting try; last: W held through an auto-restart"""
from ar4 import *
Q[1]="get player Rigidbody.velocity"
import subprocess
def s2(): return [x[:40] for x in re.findall(r" = (.*?)  \(",R([Q[0]]+Q[2:]))]
n=[]
def sh(m): S(m,w=640,wait=.02); n.append(m)
p=os.path.getsize(q.LOG); odd=0; tw=tt=0
for i,d in enumerate([0,.004,.008,.012,.016,.02,.025,.03,.04,.06]):
    R(["restart zzo","wait .6"]); dn("11"); time.sleep(.45); I.key(0x13,False); time.sleep(max(d,.0)); 
    up("11"); time.sleep(.05); up("13"); time.sleep(.35); a=s2(); sh("fa%d"%i); b=s2(); w=a[0]=="0"
    if w:
        ok=a[1]==b[1]=="0" and a[2]==b[2]; dn("11"); time.sleep(.1); up("11"); time.sleep(.3); c=s2(); ok=ok and c[0]=="1" and .2<float(c[1])<1.2; tw+=1
    else: c=None; ok=float(b[1])>float(a[1])>0; tt+=1
    odd+=not ok; print(d,"waits" if w else "timed","ok" if ok else "ODD",a,b,"after tap",c,flush=True)
print("F7: waits",tw,"timed",tt,"odd",odd)
R(["restart zzo","wait .7"]); dn("11"); time.sleep(1.9); a=s2(); time.sleep(.3); up("11"); b=s2(); sh("fhold"); print("W held through:",a,b)
time.sleep(2); L=log(p,"xception|\\[Error"); print("\n".join(L)); print("\n".join(log(p,"hold|started|finished|armed")[-8:]))
subprocess.run([sys.executable,"sh.py","f7_all","3","640"]+n)
