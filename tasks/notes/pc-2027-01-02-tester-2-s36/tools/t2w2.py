# the run of t2w into its end, WATCH, ESC by the key
f=F; n0=len(x.files(r).runs(G2)); g.run("release all","wait 0.3","tp %.2f %.2f %.2f 270"%(f.END,f.Y,f.Z),"wait 0.5"); r.until("the finish",lambda:f.card(g),15); r.until("on disk",lambda:len(x.files(r).runs(G2))>n0,20)
g.run("call %s %s.CloseResults"%(e2e.PLUGIN,g.mod("runresults")),"tab close","wait 0.5"); show("before WATCH",ln(IN)); k=r.mark(); S.show(r,G2); show("WATCH",rl(k)); g.run(P_("Stand",660,-716.5,0)) if 0 else None
S.hold(r); g.run(*S.stand(r,1.5)); r.shot("t2-watch"); K("01",1.5) if 0 else x.leave(r); g.run("wait 1"); show(ln(IN)); read("2 after the WATCH"); g.run(P_("Stand",660,-716.5,0),"wait 0.6",*S.tilt(5)); r.shot("t2-after"); show(errs(k)[:5]); grid("t2w",["t2-watch","t2-after"],cols=2)
