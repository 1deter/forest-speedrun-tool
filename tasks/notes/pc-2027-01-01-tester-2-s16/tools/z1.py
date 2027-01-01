b(S.SPIKES); step("29_used_heard","2") if 0 else None
o4=r.shared("41_game_options"); k=r.mark(); o4.title(r)
for PG,y_ in (("gameplay",617),("controls",488)):
    o4.open_options(r,PG); g.run("wait 0.5"); r.real("hover",0.05,556,y_); g.run("wait 0.4"); pic("z1-"+PG)
o4.shut(r); show("fov",g.get("static:TheForest.Graphics.TheForestQualitySettings","UserSettings.PlayerFOV") if 0 else "", "errors",errs(k))
