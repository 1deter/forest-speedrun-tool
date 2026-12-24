from ob import *
l=R("find NaturePlaced_WaterFalls/ max=1","find Waterfall max=400")[1].lines
S=[x for x in l if re.search(r"/Waterfall  \(|aterfall[^/]*  \(",x) and "LOD" not in x and "Waterfall/" not in x and "SFX" not in x]; print(len(S))
c={}
for x in S: 
    n=x.split("  ")[1]; c.setdefault(re.sub(r"\(\d+\)","",n)[:70],[]).append(re.search(r"\(-?[\d., -]+\)",x.split("  ")[2]).group(0))
for k,v in c.items(): print(k,len(v),v[:40:4])
