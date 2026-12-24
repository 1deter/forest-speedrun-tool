from ob import *
"""y_cv.py x,y,z,yaw,pitch ... : in a cave, brightened sheet"""
from PIL import Image
n=[]; R("tab close","tp %s 0"%" ".join(ARG[0].split(",")[:3]),"call static:TheForest.Utils.LocalPlayer GameObject.SendMessage InACave","call player GameObject.SendMessage InACave","wait 1")
print(R("get static:TheForest.Utils.LocalPlayer IsInCaves")[0].lines, G.pos())
for i,a in enumerate(ARG):
    x,y,z,w,p=map(float,a.split(",")); k="v%d"%i; n.append(k)
    R("tp %.2f %.2f %.2f %.0f"%(x,y,z,w),"set camera Transform.localEulerAngles %.0f,0,0"%p,"wait .15","shot "+k)
sheet(n,3); im=Image.open(D+"shots/s.jpg"); im.point([min(255,int(255*(v/255)**.55)) for v in range(256)]*3).save(D+"shots/s.jpg")
