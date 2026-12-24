from b import *
U=M%"updates"
import re as _r
t=R(["get BepInEx_Manager OverlayPlugin._host._modules"]); 
p=pos()
R(["problems on"]); B("reports","n1",after=.8); tab(); print(R(["problems restore"])[-150:])
B("open 100% missing","n2"); tab(); B("open 100% all","n3"); tab()
B("update",after=2.5); sh("n4"); 
for i in ("updates","update"):
    x=R(["get BepInEx_Manager OverlayPlugin._host._modules[%s]._line.Action"%i]); print(i,x[-130:])
said(p,r"ommand line: (ran|not)|xception|pdate|roblem|rofile"); sheet("B",c=3,w=640)
