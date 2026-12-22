from fly import *
b=open("BASE").read(); 
if isOn(): key("4A")
R(["restart "+b,"wait .6"]); nc(); flyto(440,85,-10); p=os.path.getsize(q.LOG); key(SC["r"]); time.sleep(1.5); print("R in flight",isOn(),P(),log(p,"oclip|Run '|Restart"))
nc(); flyto(440,95,-10); p=os.path.getsize(q.LOG); a=P(); t=R(["wait .1","capture ncfly"]); print("capture:",a,P(),isOn(),t[-250:]); print(log(p,"oclip|aptur")); dn("11"); time.sleep(.3); up("11"); print("flies on",isOn(),P()); key("4A"); time.sleep(.3)
p=os.path.getsize(q.LOG); print(R(["restore ncfly","wait 0.3","get player Transform.position","get player Rigidbody.isKinematic","wait 2.5","get player Transform.position","get player Rigidbody.isKinematic",HP])[-900:]); S("rest",w=800); a=P(); dn("11"); time.sleep(.5); up("11"); print("walks",a,P(),isOn())
