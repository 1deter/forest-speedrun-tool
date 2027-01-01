# T-1651: several markers at one place and a second group 3 m away
h29=r.shared("29_used_heard"); SP="mi-marks2"
f=lp.first(r); y=lp.calm(r)
A=[(1.2,(sb.add(57,2),"wait 0.3",sb.add(33,1),"wait 0.3",sb.add(37,1)),None),(2.6,h29.made_bomb,None),(9,(sb.add(42,3),"wait 0.3",sb.add(104,2)),None),
   (10,("tp %.2f %.2f %.2f 270"%(f.X-4,y+0.1,f.Z),"wait 0.4",sb.add(53,1),"wait 0.3",sb.add(83,2)),"end")]
out=sb.film(r,SP,A,state={"hands":True}); show(out["said"][:3]); end()
