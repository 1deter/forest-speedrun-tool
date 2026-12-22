from fly import *
b=open("BASE").read()
def ang(): return re.findall(r"= (\([^)]*\)|\S+)",R([YAW,PIT,LOOK,"get player Transform.position"]))
if isOn(): key("4A")
R(["restart "+b,"wait .5"]); p=os.path.getsize(q.LOG); nc(); flyto(428,90,-4); R(["set %s._noclip._yaw 120"%M,"set %s._noclip._pitch 25"%M,"wait .1"]); print("before",isOn(),ang())
key("3C"); time.sleep(.6); print("F2 open",OPEN(),ang()); move(8,15,5); dn("11"); time.sleep(.4); up("11"); time.sleep(1); print("  after mouse and W in the menu",isOn(),ang()); S("t-f2",w=800)
for lab,k in(("F2","3C"),("ESC",ESC)):
    key(k,.1); time.sleep(.5); print("closed by",lab,"open",OPEN(),"noclip",isOn(),ang())
    if isOn(): dn("11"); time.sleep(.3); up("11"); print("flies on",ang()); key("3C"); time.sleep(.5); print("  menu open",OPEN())
print("\n".join(log(p,"oclip|PauseEntry")))
