OPB=(630.41,92.98,-691.1)
def close_(at,m=3.5):
    o=[]
    for k in("MeshRenderer","SkinnedMeshRenderer","BillboardRenderer"):
        for l in g.run("type %s %g max=120"%(k,m),errors_ok=True)[0].lines:
            q=s.PLACE.search(l)
            if q and e2e.dist(tuple(float(v) for v in q.groups()),at)<m: o.append(l.strip()[:150])
    return o
near_(OPB); live=close_(OPB); s.show(r,W); s.view(r,"Free"); over_(OPB,1.6,1.6,45); pic("w-free"); a=g.run("type MeshRenderer 9999 max=3000",errors_ok=True)[0].lines
rep=[l.strip()[:150] for l in a if (lambda q: q and e2e.dist(tuple(float(v) for v in q.groups()),OPB)<2.5)(s.PLACE.search(l))]
x.leave(r); names=lambda L:{re.sub(r"^#-?\d+\s+","",l) for l in L}
show("in the replay alone",*["\n "+l for l in sorted(names(rep)-names(live))][:25]); show("live",*["\n "+l for l in sorted(names(live))][:25])
# the bag has room for clubs, then E
ME_="static:TheForest.Utils.LocalPlayer"
def have(i): return rd("call %s Inventory.AmountOf %d false"%(ME_,i))[0]
show("clubs in the bag",have(96)); g.run("call %s Inventory.RemoveItem 96 1 true false"%ME_,errors_ok=True); show("one out",have(96)); near_(pos(c)); c0=have(96)
take(c,"s2b"); show("clubs",c0,"->",have(96),"left lying",alldrops())
