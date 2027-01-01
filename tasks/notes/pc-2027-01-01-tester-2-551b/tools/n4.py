view()
def more(tag):
    one(tag); h=[a for a in hs()]; show("    ",[(c,[(S.value(z) if not z.error else z.error[:25]) for z in g.run("get %s GameObject.activeInHierarchy"%a,"get %s ParticleSystemRenderer.enabled"%a,"get %s ParticleSystemRenderer.isVisible"%a,errors_ok=True)]) for a,c in h if S.value(g.run("get %s ParticleSystem.particleCount"%a,errors_ok=True)[0]) not in ("0","1")])
g.run("set static:TheForestAtmosphere Instance.TimeOfDay 130",errors_ok=True)
g.run(*S.stand(r,9.0)); g.run(*S.stand(r,12.0)); more("in 12.0"); pic("n4-12"); g.run(*S.stand(r,16.5)); more("12.0 to 16.5"); pic("n4-12to165")
g.run(*S.stand(r,9.0)); g.run(*S.stand(r,16.5)); more("from before to 16.5"); pic("n4-9to165")
