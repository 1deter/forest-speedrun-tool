from nc import *
p=os.path.getsize(q.LOG)
print(R(["tp 428 79 -4","wait 1","tab close","wait .3",ON])[-160:])
x=si("key",0,"4A",0.05); print(x.communicate()[0][-200:]); time.sleep(.4)
print(R([ON,YAW,PIT,"shot nc-on"])[-420:])
for lab,dx,dy in(("right",12,0),("up",0,-8)):
    a=R([YAW,PIT]); m=si("move",0.3,20,dx,dy,0.02); t=R([z for i in range(12) for z in(YAW,PIT,"wait 0.08")]); m.wait(); b=R([YAW,PIT,"get camera Transform.eulerAngles"])
    print(lab,V(a,"_noclip._yaw"),V(a,"_noclip._pitch"),"->",V(b,"_noclip._yaw"),V(b,"_noclip._pitch"),"camera",V(b,"eulerAngles"),"\n  steps yaw",V(t,"_noclip._yaw"),"pitch",V(t,"_noclip._pitch"))
print(log(p,"oclip"))
