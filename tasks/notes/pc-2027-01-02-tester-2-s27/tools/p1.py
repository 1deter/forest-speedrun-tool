P0=(m39.POND[0],m39.POND[1]+1.5,m39.POND[2]); g.run("release all","tp %.1f %.1f %.1f 0"%P0)
for i in range(6): show(i,me(),[(h,[round(v,1) for v in a]) for h,a in S.nearest(r,"Fish",60)][:8]); g.run("wait 1.5")
show([l[:160] for l in g.run("type Fish 60 max=5",errors_ok=True)[0].lines]); pic("p1")
