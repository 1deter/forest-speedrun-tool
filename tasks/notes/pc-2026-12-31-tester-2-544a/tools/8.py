g.run("call %s SuitCase.Open_Perform"%sc(),"wait 1.5"); pink("8-reopened"); g.run("capture e2e-544-open","wait 3",timeout=60); c8("captured open"); m=r.mark()
for i in (1,2):
    show(ld("e2e-544-open")); g.run("wait 2.5"); c8("load %d"%i); pink("8-back%d"%i)
show(tm(m),errs(m))
