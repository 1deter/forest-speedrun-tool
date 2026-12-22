from lt import *
p=won("zzsw"); R(["call %s.SetView ThirdPerson"%PR,"set %s.Paused true"%CK])
ns=[]
for t in (10,16,22.5):
    R(["call %s.Seek %.3f"%(CK,t-float(G(CK+".T"))),"wait .6"]); n="s3_%d"%t; S(n,crop=(560,240,1360,840),w=800); ns.append(n)
print(R(["find ForestOverlay_ 40"])[-1500:]); key(ESC)
import subprocess; subprocess.run([sys.executable,"sh.py","s3_all","2","800"]+ns)
