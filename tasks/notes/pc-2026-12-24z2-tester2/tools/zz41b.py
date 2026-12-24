from ob import *
h=re.search(r"#-?\d+",[l for l in R("type WallChunkArchitect 300")[0].lines if "Built" in l and "630." in l][0]).group(0)
for d in (6,60,105,125):
    r=R(probe("Stand",630.4,-693-d,0),"wait 1.7","inspect "+h,probe("Drawn",630.4,-693,2.5,D+"shots/wd%d.txt"%d)); 
    if d in(6,): print("\n".join(q[:170] for q in r[2].lines[:26]))
    import collections; print(d,collections.Counter(l.split("|")[1] for l in open(D+"shots/wd%d.txt"%d,encoding="utf-8-sig") if "WallChunk" in l))
