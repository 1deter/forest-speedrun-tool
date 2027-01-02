# the save as it is on disk again (the last death is in the session): the slot list is looked at
R4=P.load_file(e2e.ROOT/"tests"/"rounds"/"40_caves_lab.py","r40h"); t00=time.time(); g.run("release all"); R4.fresh(r); show("loaded",round(time.time()-t00,1)); fr_("fresh")
