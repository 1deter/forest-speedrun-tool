from cr import *
load(); f=D+"cr/nokey.txt"
bridge(["restart s-17120000000a","wait 3.5","call static:Ctl1 Arm %s 8.5 false"%f,"axis Vertical 1 2.68","wait 2.7","press Take","wait 9","axis Vertical off"],60)
a=ana(f); print(a); h,r=rows(f); e=[i for i,x in enumerate(r) if int(x[11])&1][-1]
for i in (e,e+1,e+2,e+5,e+50,e+200): x=r[i]; print(i-e,int(x[11]),"%.4f %.4f %.4f"%(x[6],x[7],x[8]))
