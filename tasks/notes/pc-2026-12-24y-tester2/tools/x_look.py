from ob import *
"""x_look.py tod x,y,z,yaw,pitch ... : pictures (y = g: on the ground)"""
A=re.search(r"#-?\d+",R("type TheForestAtmosphere 9000 all")[0].lines[0]).group(0); n=[]
R("set %s TheForestAtmosphere.TimeOfDay %s"%(A,ARG[0]),"tab close")
for i,a in enumerate(ARG[1:]):
    x,y,z,w,p=a.split(",")
    R(probe("Stand",float(x),float(z),float(w)) if y=="g" else "tp %s %s %s %s"%(x,y,z,w),"wait 1.6" if y=="g" else "wait .4","set camera Transform.localEulerAngles %s,0,0"%p,"shot L%d"%i); n.append("L%d"%i); print(a,G.pos())
sheet(n)
