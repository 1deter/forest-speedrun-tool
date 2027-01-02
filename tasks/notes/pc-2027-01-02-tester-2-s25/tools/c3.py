# T-2889 3: a chair in the state; Quick load sitting; by hand after; RESTART in the first second of sitting down
b.clean(r); g.run("wait 0.5"); CP=(636,-709); e=b.put(r,"Chair",*CP,back=6); show("built",e or "ok")
if not S.nearest(r,"activateBench",60): e=b.put(r,"Chair",636,-729,back=6); show("second place",e or "ok")
g.run("tp 650 95.2 -700 270","wait 1"); clock.make_state(r,"e2e-s25-chair",(650.0,LAND[1],-700.0),hands=True,start="manual"); cap=me()
def chair(wait=2):
    h_,at=S.nearest(r,"activateBench",80)[0]; g.run("tp %.2f %.2f %.2f 0"%(at[0],at[1]+1,at[2]-1.3),"wait 1.2"); g.run("press Take","wait %g"%wait)
g.run("capture e2e-s25-chq",timeout=240); g.run("wait 0.5"); chair(); fr_("sits"); r.shot("o3-sit"); mk=r.mark(); g.run("restore e2e-s25-chq","wait 0.5",timeout=240,errors_ok=True); fr_("Quick load"); show("captured at",cap); walk(); r.shot("o3-at"); show([l[-160:] for l in r.said(mk).splitlines() if "from the seat" in l],errs(mk)[:3])
chair(); fr_("sits again"); g.run("press Take","wait 2"); fr_("up by hand"); walk("walks",.6)
for w_ in (.25,.7):
    chair(w_); fr_("sitting down for %g s"%w_); mk=r.mark(); g.run("restart e2e-s25-chair","wait 0.5",timeout=300,errors_ok=True); fr_("RESTART"); walk(); g.run("wait 1.5"); fr_("2.5 s on"); show([l[-130:] for l in r.said(mk).splitlines() if "from the seat" in l],errs(mk)[:3])
sheet("o3",["o3-sit","o3-at"],2,".png"); i=Image.open(r.folder/"o3.jpg"); i.resize((1000,int(i.height*1000/i.width))).save("C:/ForestCopies/s25-o3.jpg",quality=85)
