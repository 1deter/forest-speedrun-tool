# T-1970 4, paused: where the rows of CONTROLS and DISPLAY lie; the KEYS page and RESET ALL's question
o4.shut(r); shut()
for p_ in ("controls","display"): o4.open_options(r,p_); hov(1500,980); r.shot("q-"+p_); show(p_,rowsv())
grid("q1",["q-controls","q-display"],box=(0,.2,.75,1),w=800,cols=2); o4.shut(r)
m.typed(r,"open settings keys"); show([ (v) for v in texts("q-keys") if "reset" in v.lower()][:6]); shut()
