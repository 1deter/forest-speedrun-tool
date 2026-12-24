from ob import *
A=re.search(r"#-?\d+",R("type TheForestAtmosphere 9000 all")[0].lines[0]).group(0)
print(A,[R("get %s TheForestAtmosphere.%s"%(A,k))[0].lines for k in ("TimeOfDay","InACave","RotationSpeed")])
for q in ("aterfall","WaterFall","CaveWater"): print(q,"\n".join(R("find %s max=14"%q)[0].lines))
print([k[:60] for k in open(D+"out/kinds.txt").read().splitlines() if re.search("Fire|Bonfire",k)])
for q in ("bloodHit","BloodFX","blood"): print(q,"\n".join(x[:150] for x in R("find %s max=6"%q)[0].lines))
