from c import *
from bw import PR
RT="BepInEx_Manager OverlayPlugin._host._modules[runtimer].Run.Recorder"
st=lambda l: print("%5.1f %s state %s el %s cam %s"%(time.time()-t0,l,G(RT+".State"),G(RT+".Elapsed"),G(PR+"._camOn")),flush=True)
p=os.path.getsize(q.LOG); t0=time.time(); c(1004,638); S("p0",w=700,wait=.05); key(ESC); print("open",OPEN())
R(["select zzfr","restart zzfr","wait .8"]); key("11",.3); st("run started"); S("p1",w=700,wait=.05)
while time.time()-t0<9: time.sleep(.2)
st("9 s"); time.sleep(1.5); st("fetched"); S("p2",w=700); time.sleep(1.5); st("later")
print("fetch log:",[x[:200] for x in log(p,"Site run|xception|rror|Replay camera: on|bort")])
key("3C"); time.sleep(1); S("p3",w=700)
import subprocess; subprocess.run([sys.executable,"sh.py","p61","2","700","p0","p1","p2","p3"])
