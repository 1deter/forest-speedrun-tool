from wt import *
import subprocess
n=[]
def s(k): S("a7-"+k,w=960,wait=.05); n.append("a7-"+k)
RES(1920,1080); R(["select zzt153","tab practice","wait .8"]); ck(630,206); time.sleep(.4); s("title"); assert has_watch()
p=pos(); ck(800,510); t0=time.time()
while time.time()-t0<40 and not log(p,"Replay camera: on"): time.sleep(.2)
print("on after %.1f"%(time.time()-t0)); time.sleep(3.2); s("placed"); time.sleep(1.2); key("39"); time.sleep(.4); s("chase"); key("2F"); time.sleep(.7); s("first"); key("2F"); time.sleep(.7); s("top")
key(ESC); time.sleep(1.5); s("esc")
key("11",.1); time.sleep(.3); R(["call %s Create.CreateBuilding LeafShelter"%LP,"wait .6"]); key(SC["e"]); time.sleep(1); s("lines"); key("0F"); time.sleep(1.2); s("inv"); key("0F"); time.sleep(1); 
a=P(); dn("1E"); time.sleep(.5); up("1E"); print(a,"A ->",P())
subprocess.run([sys.executable,"sh.py","a7_all","3","760"]+n); print("\n".join(x[:200] for x in log(p,"Replay|xception|Error|uilding")))
