# T-1101: DELETE ONLINE by a real click, BACK in its box, again, the box's yes
t0=time.time(); mk=r.mark(); clk("c1","DELETE ONLINE"); show("box",p.box(r)); words("boxwords")
clk("c2","BACK"); show("after BACK: box",p.box(r),"online",onl()); g.run("wait 1")
clk("c3","DELETE ONLINE"); show("box",p.box(r)); f=fr("yes"); c=[t[0].ink for t in f.texts() if t[0].text.strip().upper() in ("DELETE","YES","TAKE IT OFF")]; show("yes candidates",c)
