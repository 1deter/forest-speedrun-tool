# its replay: each moment beside the run's, the lists of what is drawn at the two rests, third person, and the own raft before and after
w0=big()[2]; mk=S.show(r,SL); ns=["oar0","rest0","oar1","rest1"]; S.view(r,"FirstPerson")
for n in ns: g.run(*S.stand(r,o6["at"][n]["t"])); S.faded(r); r.shot("rb-"+n)
for n in ("rest0","rest1"):
    v=BB.wrong(r,o6,n); q=BB.of_run(r,n) or []; now=[u for u in BB.ALL.things((r.folder/("replay-%s.txt"%n)).read_text(encoding="utf-8")) if BB.still(u)]
    c=lambda l:(sum("Half_Log" in u.mesh for u in l),sum("oar" in (u.mesh or "").lower() for u in l),len(l)); show(n,"differ",None if v is None else len(v),(BB.ALL.line_of(v) if v else "")[:500],"(logs, oars, all) run",c(q),"replay",c(now))
S.view(r,"ThirdPerson"); g.run(*S.stand(r,o6["at"]["oar1"]["t"])); g.run("wait 1"); r.shot("rb-third"); show("own raft in the replay",big()[2])
x.leave(r); g.run("wait 1"); show("own raft before WATCH",w0,"after ESC",big()[2],errs(mk))
sheet("b2",[k+n for n in ns for k in ("run-","rb-")]+["rb-third"],4,".png"); i=Image.open(r.folder/"b2.jpg"); i.thumbnail((1900,1100)); i.save("C:/ForestCopies/s30-b2.jpg",quality=85)
