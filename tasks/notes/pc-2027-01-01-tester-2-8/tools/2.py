# T-2858 3: in the replay of the first (equal times): over the lighting, back, behind, ESC; the watcher's own fire unlit, then lit
r.step="2"; sid="e2e-58-f1"; A=(625.0,-702.0); o=S.known(r,sid); tp=7.425
RC=S.runner(r) if False else None
def own(w): show("own fire",w,"lit",BB.lit(r,A[0],A[1]-2.1),"flames drawn",end_(w))
def end_(w):
    to=r.folder/("own-%s.txt"%w.replace(" ","-")); g.run(BB.probe("Drawn",*A,12,to)); return flames(to)
g.run(*BB.look_at(A[0],A[1]-2.1,back=2.2),"wait 0.3")
for state in ("unlit","lit"):
    if state=="lit": BB.light(r,*A); g.run("wait 1.5")
    own(state+" before"); mk=S.show(r,sid); S.view(r,"FirstPerson"); RC=S.runner(r)
    g.run(*S.stand(r,tp-1.0)); g.run("call %s._clock.TogglePause"%RC); rows=[]
    for i in range(8):
        to=r.folder/("play-%s-%d.txt"%(state,i)); q=g.run("get %s._clock.T"%RC,BB.probe("Drawn",*A,12,to),"wait 0.15"); rows.append((round(S.number(q[0]),2),len(flames(to))))
    S.hold(r); show(state,"played over it (clock, flames)",rows)
    look(A,"jump-"+state,(("back",tp-0.5),("behind",tp+2),("start",0.1),("just-before",tp-0.03),("just-after",tp+0.05)))
    S.over(r,mk); g.run("wait 0.5"); own(state+" after ESC")
