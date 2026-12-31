ld_=g.run("restore e2e-tap-q1","wait 3",timeout=120)[0]; rd("loaded 1")
if "00000000" in str(zd(zn()[0][0])): g.run("restore e2e-tap-q1","wait 3",timeout=120); rd("loaded 2")
for i in range(3):
    g.run("tp 1283.92 -70.59 612.88","wait 8",timeout=60); show("in the cave",len(zn(3000)),"MGR",mg()); g.run("tp 981.5 64.5 -593.7 270","wait 8",timeout=60); rd("back %d"%i)
