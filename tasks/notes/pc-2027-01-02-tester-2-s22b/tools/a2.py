# T-1255: what parts the shark's copy has (colliders, scripts, place), own body put into it with God mode off
NR=[l for l in g.run("find ForestOverlay_Actor_animal:shark",errors_ok=True)[0].lines if "#" in l]; H=re.search(r"#-?\d+",NR[0]).group(0)
q=g.run("inspect %s"%H,"call %s GetComponentsInChildren UnityEngine.Collider true"%H,"get %s SkinnedMeshRenderer.bounds"%H,errors_ok=True); show([l[:150] for l in q[0].lines][:25]); show([ (b_.error or b_.lines[:3]) for b_ in q[1:]])
show([l[:150] for l in g.run("find shark 2000",errors_ok=True)[0].lines][:12])
