from recl import *
import shutil,subprocess
RUN="BepInEx_Manager OverlayPlugin._host._modules[runtimer].Run.Recorder"; D=os.path.dirname(q.DIR); N=[]
def s(n): S(n,w=900,wait=.05); N.append(n)
if sys.argv[1]=="cap":
    os.path.exists(D+r"\savestates\zzit.fosave") and os.remove(D+r"\savestates\zzit.fosave")
    R(["tp 867.2 130.3 -845.2 300","call %s Inventory.RemoveItem 123 3 true true"%LP,"wait 1.5"]); t=R(["capture zzit","wait 1"]); shutil.copy(D+r"\savestates\zzit.fosave",D+r"\savestates\segments\zzit.fosave"); R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload"])
p=os.path.getsize(q.LOG); R(["select zzit","restart zzit","wait 3"]); s("i0"); am=lambda: re.findall(r"returned (\d+)",R(["call %s Inventory.AmountOf 123 false"%LP])); print(am(),P(),G(RUN+".State"))
move(int(sys.argv[2]),int(sys.argv[3]),int(sys.argv[4])); time.sleep(.4); s("i1"); key("12"); time.sleep(.5); s("i2"); print(am(),G(RUN+".State"),G(RUN+".Elapsed"))
time.sleep(1.2); move(6,11,0); time.sleep(.6); s("i3"); print("mid pick at",G(RUN+".Elapsed")); key("12"); time.sleep(.5); s("i4"); print(am()); time.sleep(1.5); R(["tp 900 90 900","wait 1.2"])
subprocess.run([sys.executable,"sh.py","i_all","3","620"]+N); print("\n".join(x[:200] for x in log(p,"xception|rror|Run ")))
