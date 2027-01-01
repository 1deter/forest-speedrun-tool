o4=r.shared("41_game_options"); mk=r.mark(); PR=e2e.PLUGIN+" "+g.mod("practicerun")+"."
b("call %s %s.SelectComparison Last"%(e2e.PLUGIN,g.mod("runtimer")),"wait 0.5","get %s %s.ReferenceKind"%(e2e.PLUGIN,g.mod("runtimer")))
six.place(r,six.LIVE); g.run("wait 1.2"); b("get %s_labelCount"%PR,"get %s_labelText[0].text"%PR,"get %s_labelPos[0]"%PR); pic("t3-wait")
K("01",1.0); pic("t3-esc"); b("get %s_labelCount"%PR)
o4.click(r,o4.PAUSE_MENU+"Panel - Main/Button - Options",1.0); pic("t3-opt"); o4.turn(r,"gameplay"); pic("t3-gameplay")
# F2 on the options page, then EDIT HUD
K("3c",0.8); pic("t3-opt-f2"); m.typed(r,"open edit hud"); pic("t3-opt-edit"); K("3c",0.8); pic("t3-opt-edit-f2"); g.run("tab close","wait 0.5"); pic("t3-after")
show("options up",o4.is_open(r)); o4.shut(r); pic("t3-shut")
# F2 in play, closed by F2, then EDIT HUD
K("3c",0.8); pic("t3-f2"); K("3c",0.5); pic("t3-f2-closed"); m.typed(r,"open edit hud"); pic("t3-edit"); g.run("tab close","wait 0.6"); pic("t3-end"); show(errs(mk))
