for w_,h_ in ((1920,1080),(2560,1440),(2560,1664)):
    r.window(w_,h_); g.run("wait 0.6"); m.typed(r,"open settings game"); g.run("wait 0.3"); r.shot("k%d"%h_); show(Image.open(r.folder/("k%d.png"%h_)).size); m.typed(r,"open settings deaths"); g.run("wait 0.3"); r.shot("kd%d"%h_)
r.window(*m.BIG)
