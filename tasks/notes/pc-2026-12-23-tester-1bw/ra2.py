from ra import *
import sys
nd=[d for d in doors() if not d[1].startswith("631.1")]; print(nd)
r=Script(tag,S); r.L=[]; D="get %s WallDoor._targetRb.rotation.eulerAngles"%nd[0][0]; DT="get %s WallDoor._target.localEulerAngles"%nd[0][0]
x,y,z=map(float,nd[0][1].split(","))
r.do("tp %.1f 95.2 %.1f 270 5"%(x+2.3,z+1.5),"wait .5"); r.shot("new door shut",.1); r.do("axis Vertical 1 .45","wait .5",D); r.shot("new door pushed",.1); r.do("tp %.1f 95.2 %.1f 270 5"%(x+1.7,z+.4),"wait .6",D,"press Take 2","wait .8",D,DT); r.shot("locked",.0)
r.do("tp 665 95.3 -700 270 0","wait .6",GA%() if 0 else GA); r.shot("gate before use",.1); r.do("press Take 4","wait .35",GA); r.shot("gate shutting",0); r.do("wait .9",GA); r.shot("gate shut",0); r.do("press Take 4","wait 1.2",GA); r.shot("gate open again",0)
r.go(end="tp 650 95.3 -664 0",w=170)
