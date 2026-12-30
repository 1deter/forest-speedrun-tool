g.run("restart e2e-r9-panels-older","wait 2",timeout=200)
g.run("tp -1298.4 -180.7 1224.6 95",*s.tilt(5)); g.run("wait 0.8"); show("cave after RESTART",cnt()); pic("chop-restart")
g.run("tp 41.6 82.6 669.5 270","wait 3","call %s Inventory.Equip 80 false"%ME,"wait 1")
at=n9.here(r); show(at); c.make_state(r,"e2e-r9-row",at,start="manual")
def row(): return [(h,p,g.get(h,"BreakWoodSimple.Health"),g.get(h,"Transform.eulerAngles")) for h,p in s.nearest(r,"BreakWoodSimple",20)]
def face(z,x=40.9): g.run("tp %.2f %.2f %.2f 270"%(x,at[1],z),*s.tilt(5)); g.run("wait 0.6")
R0=row(); show(len(R0),[(q[1],q[2]) for q in R0]); g.run("tp 43.5 83 669.5 270","wait 1"); pic("row-0")
face(671.5); g.run("press Fire1 5","wait 1.4"); show("one hit",[(q[1][2],q[2]) for q in row()])
face(668.9)
for i in range(6):
    g.run("press Fire1 5","wait 1.4"); q=row(); show(i+1,len(q),[(v[1][2],v[2]) for v in q])
    if len(q)<len(R0): break
g.run("tp 43.5 83 669.5 270","wait 1"); pic("row-1")
