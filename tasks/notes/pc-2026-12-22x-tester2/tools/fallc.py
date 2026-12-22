import b
from PIL import Image,ImageDraw
P="call static:RD132"; T=[4.4,4.55,4.7,4.85,5.0,5.2,5.5]; B=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\bridge"
L=["set static:Cheats NoEnemies true",P+"Rep Watch C:/ForestCopies/t21/runs/fall_mutant_male.run s-16a000000001","wait 2",P+"Fx At"]
for i,x in enumerate(T): L+=[P+"Rep At %.2f Chase 100"%x,"wait 0.15","shot c%d"%i]
b.run("\n".join(L+[P+"Fx Off",P+"Rep Stop","set static:Cheats NoEnemies false"]),50)
o=Image.new("RGB",(7*230,300))
for i,x in enumerate(T):
    m=Image.open(B+"\\c%d.png"%i).convert("RGB"); w,h=m.size; m=m.crop((int(w*.3),0,int(w*.7),h)).resize((228,298)); ImageDraw.Draw(m).text((6,20),"WATCH %.2f"%x,fill=(255,40,40)); o.paste(m,(i*230,0))
o.save(r"C:\ForestCopies\t21\out\fallc.jpg",quality=85)
