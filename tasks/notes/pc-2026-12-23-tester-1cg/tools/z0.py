from s3 import *
J=[0,.01,.03,.06,.1,.2,.33,.5]; L=[]
for i,t in enumerate(J): L+=["~Rep At %.3f FirstPerson 1"%t,"wait .15","shot pz%d"%i,"wait .05"]
q(L,60); strip("pz",J,4,"pz")
