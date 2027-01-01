A=r.shared("05_clock_start") and "static:TheForestAtmosphere"; H="get %s Instance.TimeOfDay"%A
beside(); g.run(*s.tilt(62),"wait 1"); show("hour",vals(H)); r.shot("17-before")
incave(); show("hour in the replay",vals(H)); end(); g.run("wait 1"); show("hour after",vals(H),feet()); r.shot("17-after-1"); g.run("wait 6"); show("hour",vals(H)); r.shot("17-after-7")
