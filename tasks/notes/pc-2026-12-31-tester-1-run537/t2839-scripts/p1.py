W="e2e-deadA"
out=s.film(r,W,[(14,("wait 0.1",),"end")],state=None); P1=out["place"]; show("film",P1,list(out["at"]),[l[:160] for l in out["said"] if "actors" in l or "bodies" in l.lower()])
def roots(): return {re.search(r"#-?\d+",l).group(0):l.strip()[:110] for l in g.run("roots max=6000",errors_ok=True)[0].lines if re.search(r"#-?\d+",l)}
show("roots",len(roots()),list(roots().values())[:3])
con=g.run("type DebugConsole 99999 all max=2",errors_ok=True)[0].lines; show(con[:2]); show([q.error or q.lines[:3] for q in g.run("members DebugConsole _spawnanimal","members animalHealth Hit","members EnemyHealth Hit","members DamageCorpse CutDown",errors_ok=True)])
show("animals",[(a[0],[round(v,1) for v in a[1]]) for a in s.nearest(r,"animalHealth",250)[:8]])
