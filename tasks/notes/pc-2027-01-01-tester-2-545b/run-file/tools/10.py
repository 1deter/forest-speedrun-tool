S="static:TheForest.Utils.LocalPlayer"; H="get %s Stats.Health"%S
b(H,"call player PlayerStats.Hit 30 true Physical","wait 1",H,"get %s FpCharacter.Locked"%S,"get %s FpCharacter.enabled"%S,"get %s AnimControl.introCutScene"%S,"get %s AnimControl.playerCollider.enabled"%S,"get %s Stats.IsInNorthColdArea"%S) if 0 else None
q=g.run(H,"call player PlayerStats.Hit 30 true Physical","wait 1",H,"get %s FpCharacter.Locked"%S,"get %s AnimControl.playerCollider.enabled"%S,"get static:Cheats GodMode","fields player PlayerStats",errors_ok=True)
for a in q[:-1]: show(a.cmd[-50:],a.error or a.lines[-1:])
show([l.strip()[:90] for l in q[-1].lines if any(t in l.lower() for t in ("dead","immun","invul","doingstart","hitreact","damage","sleep"))][:20])
