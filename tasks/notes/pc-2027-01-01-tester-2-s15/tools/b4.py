f=lp.first(r); r.window(2560,1440); g.run("call %s._replayCam.Place %.2f,%.2f,%.2f 8 272"%(RU,f.X+6,98,f.Z+0.3),"wait 1"); pic("b4-line"); r.window(*m.BIG); g.run("wait 0.6")
m.typed(r,"open practice"); g.run("wait 0.4"); show("replay on",x.on(r)); words("b4w"); clk("b4-pick","zze"); words("b4x"); pic("b4x"); end()
