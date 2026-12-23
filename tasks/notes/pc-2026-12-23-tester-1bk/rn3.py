from rn1 import *
from lt import fin
p=os.path.getsize(q.LOG); T.clear()
R(["destroy "+x[0] for ty in ("BuildingHealth","Craft_Structure") for x in objs(ty,80)]+["set static:TheForestAtmosphere Instance.TimeOfDay 60","select zzb1","restart zzb1","wait 1.5","axis Vertical 1 0.2","wait .5"])
a=place("Shelter","640 95.3 -715 0"); R(["tp 646 95.3 -715 0","wait .5"]); b=place("LogHolder","646 95.3 -715 0"); print(a,b)
x1,z1,x2,z2=[float(v) for v in (a[0][2],a[0][4],b[0][2],b[0][4])]
R(["tp %.1f 95.3 %.1f 0"%(x1,z1-5),"wait .9"]); SS("p0"); key("0F"); time.sleep(1.5); SS("p1"); key("0F"); time.sleep(1.5); SS("p2")
for k,f in enumerate((.35,.55,.75,.95)): R(["tp %.1f 95.3 %.1f 0"%(x1+(x2-x1)*f,min(z1,z2)-2.5),"wait .9"]); SS("p%d"%(3+k))
R(["get #%s Craft_Structure._type"%b[0][0].strip("#")]); print(T); fin("zzb1"); json.dump(T,open("rn3.json","w")); print("\n".join(l[:230] for l in log(p,"Replay cards|xception|finished")))
