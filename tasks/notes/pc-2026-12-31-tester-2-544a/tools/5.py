standp(); g.run("capture e2e-544-shut","wait 3",timeout=60); c8("captured shut"); pink("5-shut")
g.run("call %s SuitCase.Open_Perform"%sc(),"wait 1.5"); pink("5-open"); m=r.mark()
g.run("press Take","wait 0.9"); pink("5-taken")
for i in (1,2):
    show(ld("e2e-544-shut")); g.run("wait 2.5"); c8("load %d"%i); pink("5-back%d"%i)
show(tm(m),errs(m))
