from bw import *
import subprocess
def at(t): v=float(G(CK+".T")); R(["call %s.Seek %.3f"%(CK,t-v),"wait .3"])
R(["call %s.SetView FirstPerson"%PR]); N=[]
bx=(500,150,1420,800)
print("before",clk()[0]); key("39")
for k,t in dict(e1=97.0,e5=109.2,f0=129.2,f2=133.5).items():
    at(t-2); time.sleep(1.9); S("w_"+k,crop=bx,w=640,wait=.05); print(k,clk()[0]); N.append("w_"+k)
subprocess.run([sys.executable,"sh.py","w_all","4","640"]+N)
key(ESC); time.sleep(1.2); R(["tab views","wait .6"]); S("pv0",w=1300)
