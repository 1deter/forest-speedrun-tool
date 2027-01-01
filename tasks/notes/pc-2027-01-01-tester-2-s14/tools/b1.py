def shapes(tag):
    for s_ in ((1920,1080),(1440,1080),(1024,768)):
        r.window(*s_); show(tag,s_,{q:sh_(q) for q in PG}); h.close(r); pic("%s-%d"%(tag,s_[0]))
    r.window(*m.BIG)
# middle: timer to 960,500, value to 960,150 (inputs stands there)
x,y,k=px("timer"); drag_(x,y,960,540); x,y,k=px("ShowSpeed"); drag_(x,y,960,180)
shapes("mid")
show(errs(mk),round(time.time()-t0))
