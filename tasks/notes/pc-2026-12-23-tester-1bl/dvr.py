from gcur import *
INV=LP+" Inventory."
def mark(n): return lambda: S(n,w=960,wait=0)
R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","set static:TheForestAtmosphere Instance.TimeOfDay 82","call %sAddItem 143 1 true false null"%INV,"call %sEquip 143 false"%INV,"call %s Stats.UseRebreather true"%LP,"call %sAddItem 29 5 true false null"%INV,"wait 1"])
A=[(.3,"open",K("21")),(2.2,"fire",lambda:(goto(587,872),gclick())),(4.6,"close",K("21")),(6.6,"bomb",B("call %sEquip 29 false"%INV)),(11,"stash",B("call %sStashEquipedWeapon false"%INV)),(12,"dive",B("tp 330 33 1405 0","hold Crouch 2")),(15,"bookuw",K("21")),(17.2,"bookuw2",K("21")),(19,"surf",B("tp 330 40.6 1405 0")),(22.5,"land",B("tp 650 95.05 -693 0")),(25,"bookl",K("21")),(27,"bookl2",K("21")),(29,"end",lambda:None)]
rec2("zzdv",[],A,"dv")
F=os.listdir("../fr/dv"); from PIL import ImageDraw; import json; T=json.load(open("dv.json")); s=Image.new("RGB",(5*264,4*149))
for i,t in enumerate([1.2,2.4,4.2,5.4,8.0,9.0,10.5,12.6,13.5,14.5,15.6,16.4,17.0,18.5,20,21.5,22.5,24.0,26.5,28]): f=min(F,key=lambda f:abs(float(f[:-4])-t-.5)); im=Image.open("../fr/dv/"+f).resize((262,147)); ImageDraw.Draw(im).text((3,3),f[:-4],fill=(255,0,0)); s.paste(im,(i%5*264,i//5*149))
s.save("../shots/dvrun.jpg",quality=86)
