from item1 import *
import math
T="get BepInEx_Manager OverlayPlugin._host._modules[practicerun]._timer.Run"
D=os.path.join(os.path.dirname(q.DIR),"segments","zz-st.txt")
s=re.findall(r"^#\S+  \S*Stick\S*  \(([^)]*)\)",R(["type PickUp 30"]),re.M); x,y,z=[float(v) for v in s[int(sys.argv[1]) if len(sys.argv)>1 else 0].split(",")]
t=open(D).read(); t=re.sub(r"spawn .*","spawn    = %.2f %.2f %.2f 0.00 0.00"%(x,y+2.35,z-.9),t); open(D,"w",newline="\n").write(t)
R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","restart zzst","wait .8"]); print("start",rd(),P(),(x,y,z)); key("11",.03); move(30,0,25); time.sleep(.3); S("w0",w=900)
r=lambda:[re.search(r"= (\S+)",l).group(1) for l in R([T+".Elapsed",T+".Splits.Count"]).splitlines() if " = " in l]
a=r(); key("12",.05); b=r(); print("clock/splits before E",a,"after",b,rd()); S("w1",w=900); time.sleep(1)
R([I_+"StashEquipedWeapon false","wait 1.2"]); print("put away",r(),rd()); S("w2",w=900)
