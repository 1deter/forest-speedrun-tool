from fly import *
b=open("BASE").read(); FC="get %s._freeCamOn"%M
def ang(): return re.findall(r"= (\([^)]*\)|\S+)",R([YAW,PIT,LOOK,"get player Transform.position"]))
if isOn(): key("4A")
R(["restart "+b,"wait .5"]); R(["tab views","wait .3"]); cl(468,269); S("t-tick",w=800); print("ticked",isOn(),P()); key(ESC); time.sleep(.5); print("after ESC open",OPEN(),"noclip",isOn()); S("t-fly",w=800)
flyto(428,90,-4); R(["set %s._noclip._yaw 120"%M,"set %s._noclip._pitch 25"%M]); print("before",ang())
key("3C"); time.sleep(.6); print("F2 open",OPEN(),ang()); move(8,15,5); dn("11"); time.sleep(.4); up("11"); time.sleep(1); print("  after mouse and W in the menu",ang()); S("t-f2",w=800)
key(ESC); time.sleep(.4); print("closed",OPEN(),isOn(),ang()); S("t-after",w=800); dn("11"); time.sleep(.3); up("11"); print("flies on",ang())
# freecam
key(SC["p"]); time.sleep(.4); print("freecam on",G("%s._freeCamOn"%M),"noclip",isOn(),P()); S("t-fc",w=800)
a=G("%s._freeCam.Speed"%M); I.mouse(0,0,120,0x800); time.sleep(.1); I.mouse(0,0,120,0x800); time.sleep(.3); print("freecam wheel",a,"->",G("%s._freeCam.Speed"%M),R([q.HELD]).split("\n")[1]); I.mouse(0,0,-240&0xffffffff,0x800); time.sleep(.3); print("  back",G("%s._freeCam.Speed"%M))
key("4A"); time.sleep(.4); print("noclip key in freecam: freecam",G("%s._freeCamOn"%M),"noclip",isOn()); S("t-nc2",w=800); key("4A"); print("off",isOn(),P())
