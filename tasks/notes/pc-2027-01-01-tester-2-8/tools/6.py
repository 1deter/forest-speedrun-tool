# T-2858 3, the rest: the watcher's own fire there is not lit
r.step="6"; A=(625.0,-702.0); sid="e2e-58-f1"; BB.clean(r); BB.must(r,"Fire",*A); g.run(*BB.look_at(A[0],A[1]-2.1,back=2.2),"wait 0.3")
def own(w):
    to=r.folder/("own6-%s.txt"%w); g.run(BB.probe("Drawn",*A,12,to)); show("own",w,"lit",BB.lit(r,A[0],A[1]-2.1),flames(to)); r.shot("own6-"+w)
own("before"); mk=S.show(r,sid); S.view(r,"FirstPerson"); look(A,"own6",(("behind",9.4),("back",6.9),("behind2",9.4)),("behind","back")); S.over(r,mk); g.run("wait 0.5"); own("after")
