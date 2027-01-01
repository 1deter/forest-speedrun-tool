def own3(n):
    for yw in (250,290): g.run("tp %.2f %.2f %.2f %d"%(*CP,yw),"wait 1.5",*s.tilt(15)); g.run("wait 0.4"); r.shot("%s-%d"%(n,yw))
own3("28-own"); g.run("tp %.2f %.2f %.2f 290"%CP,"wait 1.5",*s.tilt(15)); m=wc(); look("28-b")
for dy in (20,-40): turn("28-b-t%d"%dy,dy)
g.run("set %s._replayCam._pitch 20"%RU,"wait 0.6"); r.shot("28-b-down"); end(); r.shot("28-esc"); g.run("wait 1"); r.shot("28-esc1")
g.run(*s.STASH); cave(); wc(); look("28-e"); turn("28-e-t20"); turn("28-e-t-40",-40); g.run("set %s._replayCam._pitch 20"%RU,"wait 0.6"); r.shot("28-e-down"); end(); show([(k,diff("28-b-"+k,"28-e-"+k)) for k in ("player","free","t20","t-40","down")],errs(m))
