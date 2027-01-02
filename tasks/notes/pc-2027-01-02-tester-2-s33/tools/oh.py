# the options' helpers: which row is lit, what the sliders say, a walk down a page by the pad's axis
import json
OM=o4.O; lit_=lambda: int(o4.of(r,"_lit") or -1)
ST=1000
def retv(b_): q=re.search(r'returned "?([^"\r\n]*)"?'," ".join(b_.lines)); return q.group(1).strip() if q else (b_.error or "?")[:40]
def slv(n=16): return [retv(q)[:7] for q in g.run(*["call %s SliderValue %d"%(OM,i) for i in range(n)],errors_ok=True)]
def rowsv(): return {k:o4.value(r,i) for k,i in o4.names(r).items()}
def nm_(i):
    if i<0: return "pointer"
    if i>=ST: return "slider%d"%(i-ST)
    return next((k for k,v in o4.names(r).items() if v==i),"?%d"%i)
def stp(d=-1,w=.35): g.run("axis Vertical %d 0.2"%d,"wait %g"%w); return lit_()
def hov(px,py): r.real("hover",0.2,px,py); g.run("wait 0.4"); return lit_()
def to(name,most=16):
    for _ in range(most):
        if nm_(lit_())==name: return True
        stp()
    show("not reached",name,nm_(lit_())); return False
def to(name,most=14):
    for d_ in (-1,1):
        for _ in range(most):
            if nm_(lit_())==name: return True
            stp(d_)
    show("not reached",name,nm_(lit_())); return False
def sop(k,w=.6): g.run("set static:TheForest.Utils.Input IsGamePad true","axis SetOption %d 0.2"%k,"wait %g"%w,errors_ok=True)
ddo=lambda: o4.of(r,"_dd.IsOpen"); cu=lambda: o4.of(r,"_dd._pick.Cursor")
