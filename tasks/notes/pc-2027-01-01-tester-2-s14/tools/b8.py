h.close(r); g.run("tab close","wait 0.5"); r.restart_game()
r.window(1440,1080)
def keep(s_): return {k_:s_[k_] for k_ in ("left","right","top","bottom","wh")}
import json
for q in PG: show(q,"before the restart",json.load(open("C:/ForestCopies/mh/%s.json"%q)),"after",keep(sh_(q)))
pic("restarted"); show("profile",h.hud(r,"_activeCfg.Value"))
