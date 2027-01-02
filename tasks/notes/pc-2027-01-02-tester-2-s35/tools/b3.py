# T-2199 8: RESET ALL KEYS' SURE?, then ENTER, then ESC; nothing may be reset
m.typed(r,"open settings keys"); mk=r.mark(); AR=lambda: g.run("get static:UnityEngine.Time unscaledTime","get %s"%at("settings","_resetKeysArmedUntil"))
ar=lambda: (lambda a,b_: float(a)<=float(b_))(*[e2e.parse_value(q.lines[0]) for q in AR()])
def arm(): r.real("click",0.1,1743,190); g.run("wait 0.15")
arm(); a0=ar(); K("1c",.1); a1=ar(); r.shot("rk-1"); show("click: armed",a0,"ENTER: armed",a1,"panel",G("mainwindow","PanelOpen"))
g.run("wait 3"); show("after 3 s",ar()); arm(); a0=ar(); K("01",.5); show("click: armed",a0,"ESC: panel",G("mainwindow","PanelOpen"))
m.typed(r,"open settings keys"); show("open again: armed",ar(),"said",[q[-90:] for q in r.said(mk).splitlines() if "reset" in q.lower()]); shut()
