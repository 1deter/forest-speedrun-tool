go("b"); cz("13-A-open","b"); go("c",4); cz("13-B-before","c")
m=w1(); a1("shut","13-r-shut",-0.2); a1("open","13-r-open",1.0); end(); g.run("wait 1"); show("replay on",x.on(r),d.here(r)); cz("13-B-after","c"); g.run("wait 2"); cz("13-B-3s","c")
show(fails(m),errs(m))
