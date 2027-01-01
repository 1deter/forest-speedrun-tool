K("01",0.6); g.run("call "+vp("ClearHidden"),"set %s false"%vp("_draw.ShowColliders"),errors_ok=True); show("filter",vg("_filterMode"),vg("_freeCamOn"),vg("_shapesHidden"))
r.shared("line"); m.typed(r,"killclosestenemy"); g.run("wait 1"); r.cheats(GodMode=True,NoEnemies=True)
show("type",[l[:110] for l in g.run("members static:TheForestQualitySettings Shadow",errors_ok=True)[0].lines][:8],g.run("get static:TheForestQualitySettings UserSettings.ShadowLevel",errors_ok=True)[0].lines)
d.walk_in(r); d.through(r); g.run("wait 5"); show("cave",lp.here(r),g.get("camera","Transform.eulerAngles"),[l[:100] for l in g.run("inspect Cave_Blockers",errors_ok=True)[0].lines][:2]); end()
