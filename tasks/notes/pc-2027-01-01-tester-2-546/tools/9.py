W="static:ForestOverlay.Game.WatchCost Frames."
show(vals("get "+W+"_now.Names","get "+W+"_now.Names[0]","get "+W+"_now.Took[0]","get "+W+"_now.Number"))
show([ (c.error or c.lines)[:6] for c in g.run("help",errors_ok=True)][0])
