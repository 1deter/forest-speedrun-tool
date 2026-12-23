"""n2.py: the same run goes on: the new door shut, pushed, locked, gate used; then the end; joins the times of n1"""
from ra import *
o=open(BR+r"\out.txt",encoding="utf-8",errors="replace").read(); i=o.rfind("~n1") ; T1=[float(x) for x in re.findall(r"Recorder\.Elapsed = (-?[\d.]+)",o)]
T1=T1[-14:]; print(T1)
notes="old door shut|old door pushed|old door hangs|gate just built|gate opened itself|spike set|deadfall|noose|spike before|spike sprung|deadfall before|deadfall down|new door built|new door later".split("|")
nd=[d for d in doors() if not d[1].startswith("631.1")]; print(nd); x,y,z=map(float,nd[0][1].split(","))
D="get %s WallDoor._targetRb.rotation.eulerAngles"%nd[0][0]; DT="get %s WallDoor._target.localEulerAngles"%nd[0][0]
r=Script("n2",S); r.L=[]
r.do("tp %.1f 95.2 %.1f 270 5"%(x+2.3,z+1.5),"wait .5"); r.shot("new door shut",.1); r.do("axis Vertical 1 .45","wait .5",D); r.shot("new door pushed",.1)
r.do("tp %.1f 95.2 %.1f 270 5"%(x+3.2,z+1.5),"wait .5",D); r.shot("new door from afar",.1)
r.do("tp %.1f 95.2 %.1f 270 5"%(x+1.6,z+1),"wait .5","axis Vertical 1 1.0","wait 1.1",D); r.shot("walked through",.1)
r.do("tp %.1f 95.2 %.1f 270 5"%(x+1.7,z+.4),"wait .6","press Take 2","wait .8",D,DT); r.shot("locked",0)
r.do("tp 663.9 95.3 -693.8 270 0","wait .6",GA); r.shot("gate before use",.1); r.do("press Take 4","wait .35",GA); r.shot("gate shutting",0); r.do("wait 1",GA); r.shot("gate shut",0)
r.go(end="tp 650 95.3 -664 0",w=170)
a=json.load(open("../out/n2.json")); n=len(T1); k=len(a["T"]); import shutil
for m in range(k): shutil.copy(BR+r"\n2_l%d.png"%m,BR+r"\n1_l%d.png"%(n+m))
a["T"]=list(zip(T1,notes))+a["T"]; json.dump(a,open("../out/n1.json","w")); print(len(a["T"]))
