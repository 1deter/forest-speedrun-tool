from fly import *
b=open("BASE").read(); R(["setting game.godmode false","restart "+b,"wait .8"])
if isOn(): key("4A")
nc(); flyto(428,75.4,-4); land("under",look=(50,0))
R(["restart "+b,"wait .8"]); nc(); flyto(428,178.5,-4); land("high",settle=0.6,look=(50,40))
for i in range(6): time.sleep(.8); print("  fall",R(["get player Transform.position",VEL,HP]).replace("\n"," ")[60:420:1][:0], re.findall(r"= (\([^)]*\)|[\d.]+)",R(["get player Transform.position",VEL,HP])))
R(["setting game.godmode true","restart "+b])
