from recl import *
import json,subprocess,threading
RUN="BepInEx_Manager OverlayPlugin._host._modules[runtimer].Run.Recorder"; T={}; N=[]; C=[]
def burst(names,gap=.12):
    """several shots in one bridge batch, each with the run's clock and the hold's 0 to 1"""
    b=[]
    for n in names: b+=["get %s.Elapsed"%RUN,"get static:TheForest.Utils.Input DelayedActionAlpha","shot L"+n,"wait %.2f"%gap]
    def go():
        r=R(b+["wait .2"]); v=re.findall(r"(?:Elapsed|Alpha) = ([\d.]+)",r)
        for i,n in enumerate(names): T[n]=float(v[2*i]); C.append((n,v[2*i],v[2*i+1]))
    th=threading.Thread(target=go); th.start(); N.extend(names); return th
def s(n): burst([n]).join()
if __name__=="__main__":
    R(["select zzit","restart zzit","wait 2.5"]); p=os.path.getsize(q.LOG); move(5,10,0); time.sleep(.3); key("12"); time.sleep(1); assert G(RUN+".State")=="Running"
    off=el(); g=Grab(); m=lambda n: T.__setitem__(n,round(time.time()-off,2))
    key("0F"); time.sleep(1.5); m("inv"); time.sleep(.3); key("0F"); time.sleep(1.3)
    key("21"); time.sleep(1.5); m("book"); time.sleep(.3); key("21"); time.sleep(1.5)
    move(6,11,0); time.sleep(.6); m("E1"); dn("12"); time.sleep(1.5); up("12"); time.sleep(3.2)
    move(4,-60,0); time.sleep(.6); m("E2"); dn("12"); time.sleep(.1); move(4,76,0,.01); m("aimed2"); time.sleep(1.6); up("12"); time.sleep(3)
    off2=el(); g.end("t65",off); print("drift %.3f"%(off2-off)); R(["tp 900 90 900","wait 1.2"]); json.dump(T,open("t65.json","w")); print(T); print("\n".join(x[:220] for x in log(p,"finished|xception|rror")))
