# noclip by its own key, W, SPACE; then Views > WORLD
y=lp.calm(r); show("key",[l for l in (e2e.CONFIG/"com.forestoverlay.cfg").read_text("utf-8","replace").splitlines() if "noclip" in l.lower()][:4] if (e2e.CONFIG/"com.forestoverlay.cfg").exists() else list(e2e.CONFIG.parent.glob("*.cfg"))[:5])
shut(); r.g.run("tp %.2f %.2f %.2f 270"%(F.X,y+0.2,F.Z),"wait 1")
a=lp.here(r); K("4a",0.6); show("on",vg("NoclipOn")); sh("a1-on"); r.real("key",0,"11",1.2); g.run("wait 0.3"); c=lp.here(r); show("W moved",round(e2e.dist(a,c),2),a,c)
r.real("key",0,"39",1.2); g.run("wait 0.3"); d_=lp.here(r); show("SPACE up",round(d_[1]-c[1],2)); sh("a1-up")
K("4a",3); show("on",vg("NoclipOn"),"above ground",round(lp.here(r)[1]-y,2))
V.page(r,V.WORLD); words("a1-page"); pic("a1-page"); end()
