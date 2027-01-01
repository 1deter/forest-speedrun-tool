# Game off: what Settings > GAME shows; then the run lock on the freecam
r.option("features.Game","off"); m.typed(r,"open settings game"); g.run("wait 0.4"); words("e7-off"); pic("e7-off"); r.option("features.Game","on"); g.run("wait 0.3"); words("e7-on"); pic("e7-on"); shut(); end()
