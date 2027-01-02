q=g.run(PR%"Report","get static:ForestOverlay.Game.SoundProbe Paths",errors_ok=True)
for y in q: show(len(y.lines),[v[:400] for v in y.lines][:25],y.error)
