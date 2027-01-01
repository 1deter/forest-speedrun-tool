go("case"); g.run("capture e2e-544-B","wait 3",timeout=60); cz("15-B-captured","case")
m=w1(); a1("open","15-r-open",1.0); show(ld("e2e-544-B")); g.run("wait 2.5"); show("replay on",x.on(r),d.here(r)); cz("15-B-loaded","case")
go("c",4); cz("15-third","c"); go("b"); cz("15-A-back","b"); show(fails(m)[-3:],errs(m))
