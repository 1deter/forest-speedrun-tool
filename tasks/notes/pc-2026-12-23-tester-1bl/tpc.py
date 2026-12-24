from gcur import *
V="%s WaterViz."%LP
def lamp(): return [G(V+x) for x in("LightGO.activeInHierarchy","Light1.enabled","Light1.intensity")]
key("11",.3); time.sleep(.3); R(["call %s Stats.UseRebreather true"%LP,"tp 330 33 1405 0","hold Crouch 1.5","wait 1.8"]); print("own dive",lamp()); S("own1",w=640,wait=0); R(["tp 650 95.05 -689 0","wait .5"])
p=won("zzdv"); 
def to(t,n): R(["call %s.Seek %.3f"%(CK,t-float(G(CK+".T"))),"wait .25"]); S(n,crop=(480,270,1440,810),w=640,wait=0); return n
C="get camera Transform.position"; A="get camera Transform.eulerAngles"
R(["set %s.Paused true"%CK,"call %s.SetView Free"%PR]); to(3.5,"zz"); print(R([C,A])[-300:])
dn("11"); time.sleep(.6); up("11"); time.sleep(.2); print(V and re.findall(r"= (\(.*?\))",R([C,A])))
for _ in range(12):
    y=float(re.findall(r"= \(([^)]*)\)",R([A]))[0].split(",")[1]); 
    d=(180-y)
    if abs(d)<6: break
    move(4,int(max(-90,min(90,d*2))),0)
print(re.findall(r"= (\(.*?\))",R([C,A]))); N=["own1"]+[to(t,"f%d"%i) for i,t in enumerate([1.3,1.5,1.75,3.5,5.25,5.5,5.7])]
key(ESC); time.sleep(.8); subprocess.run([sys.executable,"sh.py","tpb","4","420"]+N)
