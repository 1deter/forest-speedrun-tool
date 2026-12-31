def amt(): return [l.strip()[:120] for l in rd("get %s Inventory.RightHand._itemId"%"static:TheForest.Utils.LocalPlayer")]
# step 2: E takes the club where it lies
def take(c,tag):
    at=pos(c); near_(at); pic(tag+"-prompt"); m=r.mark(); a=amt(); g.run("hold Take 0.5","wait 1.5"); pic(tag+"-taken"); show("hand",a,"->",amt(),"club",pos(c),"active",rd("get %s GameObject.activeInHierarchy"%c),[l.split("] ",1)[-1][:160] for l in r.said(m).splitlines() if "Bridge" not in l][-6:])
take(c,"s2")
# teeth: one more, looked at from its death on
N2=burnkill(); C2=drops(N2)
for i in range(4): show("drops",[(v[8:40],k,pos(k)) for k,v in alldrops().items()]); g.run("wait 1")
