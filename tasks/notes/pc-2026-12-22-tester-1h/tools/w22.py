from z import *
import z
z.PRE=sys.argv[1]; xyz=[float(v) for v in sys.argv[2].split(",")]; SEC=float(sys.argv[3]) if len(sys.argv)>3 else 14
RP="BepInEx_Manager OverlayPlugin._host._modules"
if not isOn(): key("4A"); time.sleep(.5)
flyto(*xyz,tol=.3); time.sleep(.5); a=xyz_=P(); st("noclip"); p=os.path.getsize(q.LOG)
def ck(x,y): click(int(x*2560/960),int(y*2560/960))
key(F2); time.sleep(.6); ("nosel" in sys.argv) or ck(700,240); time.sleep(.4); key(ENT); time.sleep(3.5); st("replay 3.5 s")
time.sleep(max(0,SEC-3.5)); st("replay ended?")
if "keep" not in sys.argv: key(ESC); time.sleep(1.5); st("after ESC"); dn("11"); time.sleep(.5); up("11"); time.sleep(.3); st("walked")
print("start",a,"now",P(),"health",G("%s Stats.Health"%LP),"grounded",G("%s FpCharacter.Grounded"%LP))
print("\n".join(log(p,"Noclip|eplay|estoring|xception|Restart|fall|armed"))); sheet()
