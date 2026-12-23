from i0 import *
import sys
E_="call %sEquip %%d false"%LP
def add(*ids): return ["call %sAddItem %d 3 true false null"%(LP,i) for i in ids]
def look(x,y,z,yaw,p,name,*pre,after=.8): return ["tp %s %s %s %s %s"%(x,y,z,yaw,p),"wait .5"]+list(pre)+["wait %s"%after,"shot i4_"+name,"wait .15"]
def sheet4(ns,out,w=480,c=4):
    h=w*9//16; o=Image.new("RGB",(c*w,-(-len(ns)//c)*h))
    for i,n in enumerate(ns):
        m=Image.open(BR+r"\i4_%s.png"%n).convert("RGB").resize((w,h)); ImageDraw.Draw(m).text((5,h-16),n,fill="yellow",stroke_width=2,stroke_fill="black"); o.paste(m,(i%c*w,i//c*h))
    o.save("../out/%s.jpg"%out,quality=78); print(o.size)
if __name__=="__main__":
    say(["type DryingRack 80","type CookStew 80","type Fire2 80","type WeaponRackSlot 80 max=1"]+add(123,142,103,207),260)
    L=look(625.1,95.8,-714.6,180,25,"dry_none")+look(625.1,95.8,-714.6,180,25,"dry_meat",E_%123)+look(646.7,95.3,-688,0,20,"rack_none","call %sStashEquipedWeapon false"%LP)+look(646.7,95.3,-688,0,20,"rack_axe",E_%80)
    L+=look(656,95,-684,0,35,"gard_none","call %sStashEquipedWeapon false"%LP)+look(664,95,-688,0,45,"fire_none")+look(672,95,-688,0,45,"stand_none")+look(672,95,-688,0,45,"stand_pot",E_%142)
    q(["tab close","call FireBuilt(Clone)/Trigger Fire2.Action_LightFire"]+L,60)
    sheet4("dry_none dry_meat rack_none rack_axe gard_none fire_none stand_none stand_pot".split(),"i4")
