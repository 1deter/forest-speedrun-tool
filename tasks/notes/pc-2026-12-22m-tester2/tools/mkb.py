R=[l.rstrip("\n") for l in open("../runs/zzt73__7.111.run",encoding="utf-8-sig")]
out=[]
for l in R:
    w=l.split("|")
    if w[0] in("b","plane","e","route"): continue
    if w[0]=="s": w[2]="%.3f"%(float(w[2])+253.4); w[3]="44.60"; w[4]="%.3f"%(float(w[4])-611.4)
    out.append("|".join(w))
B=[("LogCabin",1088,26,180),("Shelter",1072,20,180),("LeafShelter",1104,20,180),("Fire",1078,14,0),("TrapDeadfall",1084,-1,0),("TrapSwingingRock",1096,-2,0),("WaterCollector",1092,14,0),("WallEx",1100,14,90),("Raft",1112,8,0),("DryingRack",1074,3,0),("SkullLight",1080,6,0),("FishTrap",1090,5,0),("EffigyLarge",1106,0,270),("Garden",1066,2,0)]
i=next(k for k,l in enumerate(out) if l.startswith("l|"))
b=[]
for s,t in(("placed",1.0),("built",3.0)):
    for n,(k,x,z,y) in enumerate(B):
        if s=="built" and k=="LeafShelter": continue
        b.append("b|%.3f|%s|%s|%.3f|42.25|%.3f|0|%d|0|0|1.5|0|4|3|2"%(t+n*0.05,s,k,x,z,y))
out[i:i]=b
open("../runs/build.run","w",encoding="utf-8-sig",newline="\n").write("\n".join(out)+"\n")
