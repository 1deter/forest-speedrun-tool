def first1(zone,a): return a[zone].index("1")
def watched(sid,tag):
    """as it stands now, WATCH for 2 s, ESC, the own game, the camp"""
    a=R("before WATCH"); m=s.show(r,sid); g.run(TOG,"wait 2"); show("replay on:",x.on(r),[l.split("] ",1)[-1][:160] for l in r.said(m).splitlines() if "camp zones read" in l]); end(); g.run("wait 5"); show("ESC; replay on:",x.on(r),d.here(r)); go(); cmp(a,R("after ESC"),tag); show(cz(m),times(m),errs(m))
