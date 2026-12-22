from nc import *
b=open("BASE").read(); p=os.path.getsize(q.LOG); num=lambda s:[float(x) for x in s.strip("()").split(",")]
HP="get %s Stats.Health"%LP; SPD="get %s._freeCam.Speed"%M; HELD="call BepInEx_Manager OverlayPlugin._host._modules[savestates]._bridge.HeldIds"
R(["restart "+b,"wait 1"])
a=R(["get camera Transform.eulerAngles"]); si("move",0.2,20,12,0,0.02).wait(); time.sleep(.3); c=R(["get camera Transform.eulerAngles"]); print("plain game look, 240 px:",V(a,"eulerAngles"),"->",V(c,"eulerAngles"))
R(["restart "+b,"wait 1"]); si("key",0,"4A",0.05).wait(); time.sleep(.3)
def press(lab,keys):
    a=num(V(R([POS]),"position")[0]); ps=[si("key",0.2,k,0.5) for k in keys]; [x.wait() for x in ps]; time.sleep(.15)
    b2=num(V(R([POS]),"position")[0]); d=[round(y-x,2) for x,y in zip(a,b2)]; print(" ",lab,d,"= %.1f m"%sum(x*x for x in d)**.5)
press("W",["11"]);press("S",["1F"]);press("A",["1E"]);press("D",["20"]);press("E",["12"]);press("Q",["10"]);press("shift+W",["2A","11"]);press("ctrl+W",["1D","11"])
t0=R([SPD,HELD]); si("wheel",0.1,3,120,0.15).wait(); time.sleep(.4); t1=R([SPD,HELD,"shot nc-wheel"]); si("wheel",0.1,3,-120,0.15).wait(); time.sleep(.3); t2=R([SPD])
print("wheel",V(t0,"Speed"),V(t1,"Speed"),V(t2,"Speed"),"held same",re.findall(r"\[\d\] (\d+)",t0)==re.findall(r"\[\d\] (\d+)",t1))
print(log(p,"oclip|Exception"))
