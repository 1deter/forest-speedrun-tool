m.typed(r,"open settings"); g.run("wait 0.6"); t=[q for q in texts("z2") ][:28]; show(t)
n=[q for q in t if "TIMER" in q.upper()]
m.typed(r,"open edit hud") if not n else clk("z2-t",n[0]); g.run("wait 0.5"); pic("z2-page"); show([[round(v) for v in q] for q in r.shared("41_game_options").tracks(fr("z2f"))], texts("z2g")[10:50])
