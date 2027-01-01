show(r.site.base); q=xf.runs(w17.MINE)[-1]; show(q,q.stat().st_size); t=raw(w17.MINE); show(len(t)); [show(l[:160]) for l in t[:45]]; show(sorted({l.split("|")[0][:12] for l in t[45:] if "|" in l})[:30]); show(t[-3:])
show([l[22:200] for l in r.said(0).splitlines() if "Upload" in l][-3:])
