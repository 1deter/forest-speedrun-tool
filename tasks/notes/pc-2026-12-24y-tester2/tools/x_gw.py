from ob import *
"""x_gw.py <view> <t>...: the newest run of t507-gate watched at these times"""
M="OverlayPlugin._host._modules[practicerun]"; C=M+"._clock"; m=t.log.mark()
f=str(sorted((e2e.CONFIG/"runs"/"t507-gate").glob("*.run*"))[-1]).replace("\\","/"); print(f[-32:])
on=lambda:G.get(P,M+"._camOn")=="True"
if not on():
    R("call static:System.Reflection.Assembly LoadFrom C:/ForestCopies/t70/dll/Hw5.dll","set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear")
    b=R("tab close","call static:Hw5 Watch "+f)[-1]; print(b.lines[:1],b.error); e=time.time()+15
    while not on() and time.time()<e: time.sleep(.3)
print("on",on(),"dur",G.get(P,C+".Duration")); R("set %s %s._camView %s"%(P,M,ARG[0])); n=[]
for i,a in enumerate(ARG[1:]):
    R("set %s %s._camSnap true"%(P,M),"set %s %s.T %s"%(P,C,a),"set %s %s.Paused true"%(P,C),"wait .7","shot v%d"%i); n.append("v%d"%i)
sheet(n); print("\n".join(l[25:230] for l in t.log.since(m).splitlines() if "Bridge #" not in l and re.search("building|parts|xception",l))[-1000:])
