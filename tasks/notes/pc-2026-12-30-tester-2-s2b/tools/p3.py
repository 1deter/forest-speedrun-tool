import collections
n=collections.Counter()
P=s.nearest(r,"BreakWoodSimple",25)
g.run("restart e2e-r9-panels-older","wait 2",timeout=200)
g.run("call %s Inventory.Equip 80 false"%ME,"wait 1.2",errors_ok=True)
g.run("tp -1298.4 -180.7 1224.6 95",*s.tilt(5)); g.run("wait 0.6"); pic("chop-0")
def cnt(): return len(s.nearest(r,"BreakWoodSimple",25))
show("before",cnt())
for i in range(3):
    g.run("press Fire1 5","wait 1.4"); show("swing",i+1,cnt()); 
    if i==0: pic("chop-1")
pic("chop-2")
g.run("tp 39.5 83 668.9 0","wait 4"); Q=s.nearest(r,"BreakWoodSimple",20)
show("surface row",len(Q),[(h,p,g.get(h,"BreakWoodSimple.Health")) for h,p in Q[:8]]); pic("row")
