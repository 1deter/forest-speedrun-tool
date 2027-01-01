f=r.shared("replays").first(r); mk=r.mark()
g.run("axis Vertical -1 0.3","wait 1"); pic("s2-1s"); rd("run ~1 s"); g.run("wait 3.2"); pic("s2-5s"); rd("run ~5 s"); g.run("wait 4"); pic("s2-10s"); rd("run ~10 s")
show(g.run(S.elapsed(r))[0].lines)
show("\n".join(l[:1100] for l in r.said(mk).splitlines() if "asleep" in l or "laid down" in l or "rror" in l))
