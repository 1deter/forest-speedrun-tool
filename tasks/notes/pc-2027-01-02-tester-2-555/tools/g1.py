# T-1226 6: on top of a large rock, a spot there that waits for the first input
ROCK=(453.31,75.31,102.97); best=None
for dx,dz in ((0,0),(1,0),(-1,0),(0,1),(0,-1)):
    g.run("tp %.2f %.2f %.2f 270"%(ROCK[0]+dx,ROCK[1]+10,ROCK[2]+dz),"wait 3"); q=x.here(r); show("landed",q); best=max([best,q] if best else [q],key=lambda v:v[1]) if x.flat(q,ROCK)<2.5 else best
g.run("tp 448.7 77 109.6 270","wait 2"); show("plain beside it",x.here(r)); g.run("tp %.2f %.2f %.2f 270"%(best[0],best[1]+0.3,best[2]),"wait 3"); r.shot("rock"); show("best",best,r.folder/"rock.png"); b("find Cliff")
