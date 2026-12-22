"""shp.py <mode> <shot>: keys = every drawn collider's key by the code's own ShapeKeyOf, kept in keys.json; box | rock | off = the filter text."""
import sys,re,json,b
D="BepInEx_Manager OverlayPlugin._host._modules[debugview]."
def q(L): return [" ".join(x for x in r if not x.startswith("ok (")) for c,r in b.run("\n".join(L),60) if not c.startswith(("wait","echo"))]
def census():
    n=int(re.search(r"= (\d+)",q(["get "+D+"_draw._found.Count"])[0])[1])
    h=[re.search(r"(#-?\d+)",x)[1] for x in q(["get %s_draw._found[%d]"%(D,i) for i in range(n)])]
    r=q(["call static:ForestOverlay.Game.DebugDrawBehaviour ShapeKeyOf "+x for x in h])
    return [(re.search(r'returned "(.*)"',x) or [0,x])[1] for x in r]
def count(k): 
    f=lambda s:sum(s in x for x in k)
    return dict(all=len(k),rock=f("Cave_Final_Collision"),lab=f("HellCorridor/Collision"),distinct=len(set(k)))
if __name__=="__main__":
    mode,shot=sys.argv[1:3]
    if mode=="off": text=""
    else:
        K=json.load(open("keys.json"))
        text=", ".join([x for x in K if "Cave_Final_Collision" in x] if mode=="rock" else [x for x in K if "HellCorridor/Collision" in x][:1])
    print(len(text),"chars", text[:200])
    print(q(['set %s_excludeText "%s"'%(D,text)])[0][:160])
    q(["call "+D+"ApplyFilters","wait 0.8","shot "+shot,"wait 0.2"])
    k=census(); print(count(k)); 
    if mode=="off": json.dump(k,open("keys.json","w"))
    else: 
        gone=[x for x in json.load(open("keys.json")) if x not in k]; print("gone",len(gone),gone[:2])
    print(q(["get "+D+"_draw.HiddenByName"]))
