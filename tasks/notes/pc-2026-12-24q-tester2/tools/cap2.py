from s3r import *
R("restart zzs","waitidle 30","wait 1","tab close",timeout=60); p=pos()
h=near1("Fire2","",30); R("call %s Fire2.set_Fuel 100"%h)
z(H+"Steak %s %s 0 1"%(FX,FZ),H+"Light %s %s"%(EX,EZ),"wait 3"); bag(tag="bag"); print(own(state("c1")))
spot("zzs","%.2f %.2f %.2f 284 0"%p,"%.2f %.2f %.2f 3 60 3"%p,"633.6 92 -681.4 .5 60 6"); capstart("zzs"); print(own(state("c2")))
