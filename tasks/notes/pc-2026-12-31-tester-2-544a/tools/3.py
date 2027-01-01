m=r.mark(); g.run("restore e2e-544-q1","wait 1","restore e2e-544-q1",timeout=60); g.run("wait 2.5"); c8("two loads 1 s apart"); r.shot("3-two")
show(ld()); g.run("wait 2.5"); c8("one more"); r.shot("3-more")
g.run("capture e2e-544-q2",timeout=60); g.run("wait 0.5"); c8("right after a new capture"); r.shot("3-capture"); show(tm(m),errs(m))
