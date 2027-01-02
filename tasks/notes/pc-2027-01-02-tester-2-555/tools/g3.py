g.run("tp 497.28 90 72.76 270","wait 4"); q=x.here(r); show("landed on the cliff cap",q)
for dx,dz in ((9,0),(-9,0),(0,9),(0,-9)): g.run("tp %.2f %.2f %.2f 270"%(497.28+dx,95,72.76+dz),"wait 3"); show((dx,dz),x.here(r))
stood("cliff","t1226-cliff",(q[0],q[1],q[2]))
