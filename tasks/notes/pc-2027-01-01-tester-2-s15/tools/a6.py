# out of the cave again; a spot picked on Practice, its page's words
g.run("tp %.2f %.2f %.2f 270"%(F.X,lp.calm(r)+0.2,F.Z),"wait 2",errors_ok=True); show("at",lp.here(r),g.get(lp.ME,"IsInCaves"))
m.typed(r,"open practice"); g.run("wait 0.4"); clk("a6-pick","zze"); words("a6"); pic("a6"); end()
