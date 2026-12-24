"""mm.py <label> <entries>: on foot through the Cave 5 door; 10 s after each entry a clean-up by hand, memory and object counts before / after"""
import sys; sys.path.insert(0,r"../mp"); from br import *
D=r"C:\Users\user\AppData\Local\Temp\claude\s\<scratchpad id>\scratchpad\mem\out\Mem1.dll"
t=bridge(["types Mem1"])
if "Mem1" not in t.replace("types Mem1",""): bridge(["call static:System.Reflection.Assembly LoadFrom "+D])
bridge(["set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear","set static:Cheats GodMode true"])
SN="call static:Mem1 Snap"; UN="call static:UnityEngine.Resources UnloadUnusedAssets"
def snap(): 
    s=re.search(r'returned "([^"]*)',bridge([SN])).group(1).split(); d=dict(zip(s[::2],map(float,s[1::2]))); d["private"]=mem()[0]; return d
def f(d): return " ".join("%s %g"%(k,round(v,1)) for k,v in d.items())
def leg(name,walk,hand):
    pos=log_size(); b=blocks(bridge([SPK,"axis Vertical %s"%walk[0],"wait %s"%walk[1],FR,"press Take","wait 9.5",FR,SPK,INC]))
    f0=[num(x[1]) for x in b if x[0]==FR][0]; time.sleep(.5); a=snap(); time.sleep(1.8)
    sp=log_since(pos,"Spikes: ")[-1]; print("==",name,"cave",[x[1] for x in b if x[0]==INC][0][0].split("=")[1][:6],"frames:",", ".join("%+d:%s"%(int(q)-f0,m) for m,q in re.findall(r"(\d+) ms \(frame (\d+)\)",sp)))
    for l in log_since(pos,r"Performance: |xception|clean-up"): print("   log:",re.sub(r"^\[\w+\s*:\s*\w+\] ","",l)[:190])
    print("   10 s after:",f(a))
    if hand:
        a=snap(); bridge([UN,"wait 3"]); c=snap(); print("   by hand   :",f({k:c[k]-a[k] for k in a}))
    sys.stdout.flush()
INC="get static:TheForest.Utils.LocalPlayer IsInCaves"
for i in range(int(sys.argv[2])):
    bridge(["tp 598.94 69.11 940.89 104","wait 6"])
    leg("%s entry %d"%(sys.argv[1],i),("1 2.5",2.7),True); leg("%s exit %d"%(sys.argv[1],i),("-1 1.5",1.7),False)
