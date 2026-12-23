"""w64.py <spot> <tag>: WATCH, pause, drag the bar to the start with the mouse; first and third person at 0.000 and one frame in"""
from bw import *
import subprocess
def drag(x0,x1,y=1017):
    front(); I.point_at(x0,y); time.sleep(.1); safe(); I.mouse(0,0,0,2); time.sleep(.1)
    for k in range(1,11): I.point_at(int(x0+(x1-x0)*k/10),y); time.sleep(.04)
    time.sleep(.15); I.mouse(0,0,0,4); time.sleep(.3)
if __name__=="__main__":
    sp,tag=sys.argv[1:3]; key(ESC) if G(PR+"._camOn")=="True" else 0; time.sleep(.8)
    R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload"]); p=won(sp); time.sleep(1.2); key("39"); T=float(G(CK+".T")); D_=float(G(CK+".Duration")) if "error" not in G(CK+".Duration") else None; print("T",T,"dur",D_)
    N=[]
    def s(n): S(tag+n,w=900,wait=.05); N.append(tag+n); print(n,"T",G(CK+".T"),"")
    s("0"); click(960,500,"right"); time.sleep(.3)
    drag(int(41+(1880-41)*T/(D_ or 6.771)),36); time.sleep(.4); s("1"); [I.mouse(0,0,-120,0x800) or time.sleep(.08) for _ in range(6)]; time.sleep(.6); s("2"); [I.mouse(0,0,120,0x800) or time.sleep(.08) for _ in range(8)]; time.sleep(.4); key("34"); time.sleep(.3); s("3")
    subprocess.run([sys.executable,"sh.py",tag+"_all","2","760"]+N); print("\n".join(x[:220] for x in log(p,"Replay camera: on|xception|rror")))
