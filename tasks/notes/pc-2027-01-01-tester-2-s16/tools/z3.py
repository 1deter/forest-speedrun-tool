clk("z3","Timer",last=False); g.run("wait 0.5"); pic("z3-page"); show([[round(v) for v in q] for q in r.shared("41_game_options").tracks(fr("z3f"))]); g.run("tab close","wait 0.3")
