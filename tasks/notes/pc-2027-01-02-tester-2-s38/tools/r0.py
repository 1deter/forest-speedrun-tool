# which floating cabin the game has, and what the raft probe answers
show([ (q.error or q.lines)[:40] for q in g.run(P_("Kinds"),errors_ok=True)][0]); show(M.SEA, rafts()[:3])
