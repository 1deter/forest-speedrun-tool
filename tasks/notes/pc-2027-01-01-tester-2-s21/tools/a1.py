mk=r.mark(); w16=P.load_file(e2e.ROOT/"tests"/"rounds"/"16_practice_spot.py","r16h"); r.cheats(GodMode=True,NoEnemies=True)
w16.ready(r); p.show(r,w16.ROWS,p.EDIT); g.run("wait 0.6"); i=find("a1v",w16.SPLITS[0],last=False); pic("a1-edit")
if i: r.real("click",0.1,int(i[0]+5),int(i[1]+i[3]/2)); g.run("wait 0.6"); pic("a1-open"); words("a1w")
show(errs(mk))
