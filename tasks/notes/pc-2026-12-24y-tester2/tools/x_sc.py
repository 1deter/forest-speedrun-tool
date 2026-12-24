from x_pic import *
"""x_sc.py <scene>"""
A=re.search(r"#-?\d+",R("type TheForestAtmosphere 9000 all")[0].lines[0]).group(0); K="ParticlesInMainCamera"
tod=lambda v:R("set %s TheForestAtmosphere.TimeOfDay %s"%(A,v))
def sunyaw():
    l=[x for x in R("find Sun max=12 9000")[0].lines if re.search(r"/?Sun  \(",x)]; h=re.search(r"#-?\d+",l[0]).group(0); e=R("get %s Transform.eulerAngles"%h)[0].lines[0]; v=[float(q) for q in re.findall(r"-?\d+\.?\d*",e.split("=")[1])[:3]]; print("sun",e[-50:]); return (v[1]+180)%360
import math
try:
    s=ARG[0]; R("tab close")
    if s=="fall":
        tod(30); R(probe("Stand",float(ARG[1]),float(ARG[2]),float(ARG[3])),"wait 2.5"); print(G.pos()); pic("fall"+(ARG[4] if len(ARG)>4 else ""),K)
    if s=="dusk":
        W=re.search(r"#-?\d+",R("type WeatherSystem 5000 all")[0].lines[0]).group(0); tod(ARG[1]); R("call %s WeatherSystem.TurnOn Heavy"%W,"tp 652 97.5 -690 60","wait 3"); pic("raindusk",K)
    if s=="fire":
        W=re.search(r"#-?\d+",R("type WeatherSystem 5000 all")[0].lines[0]).group(0); R("call %s WeatherSystem.AllOff"%W); tod(ARG[1]); R("wait 1"); y=sunyaw(); X,Z=652,-690
        fx,fz=X,Z
        put("Fire",fx,fz,1,4,True,4); r=math.radians(y); R(probe("Stand",fx-3*math.sin(r),fz-3*math.cos(r),y),"wait .5"); f=[x for x in R("type Fire2 8")[0].lines if "#" in x]; print(f[:2]); h=re.search(r"#-?\d+",f[0]).group(0); print(R("call %s Fire2.Action_LightFire"%h)[0].error); R("wait 3"); pic("fire",K)
    if s=="fire2":
        tod(ARG[1]); y=float(ARG[4]); fx,fz=float(ARG[2]),float(ARG[3]); W=re.search(r"#-?\d+",R("type WeatherSystem 5000 all")[0].lines[0]).group(0); R("call %s WeatherSystem.AllOff"%W)
        put("Fire",fx,fz,1,4,True,4); r=math.radians(y); R(probe("Stand",fx-5*math.sin(r),fz-5*math.cos(r),y),"wait .5"); h=re.search(r"#-?\d+",R("type Fire2 8")[0].lines[0]).group(0); R("call %s Fire2.Action_LightFire"%h,"wait 3"); pic("fire2",K)
    if s=="cam":   # tod tag  runner x,y,z  camera x,y,z  target x,y,z
        tod(ARG[1]); R("tp %s 0"%ARG[3].replace(","," "),"wait 3","set static:UnityEngine.Time timeScale 0","set camera Transform.position "+ARG[4],"call camera Transform.LookAt "+ARG[5]); print(R("get camera Transform.position")[0].lines); pic(ARG[2],K); print(R("get camera Transform.position")[0].lines)
finally: thaw()
