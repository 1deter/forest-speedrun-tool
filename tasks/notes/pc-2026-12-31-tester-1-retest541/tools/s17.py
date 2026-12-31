m=r.mark(); o.open_options(r,"controls"); time.sleep(1); a=exact()[0]
clk(150,697,.4); r.shot("p1"); typ("ESC"); time.sleep(.3); clk(1300,950,.3)
show("pause menu, label, ESC",a,exact()[0],text(),"open",o.is_open(r),"notices",[l[-90:] for l in r.said(m).splitlines() if "not set" in l])
if o.is_open(r): o.shut(r)
g.run("tab close","wait 0.5",errors_ok=True); r.shot("p2")
