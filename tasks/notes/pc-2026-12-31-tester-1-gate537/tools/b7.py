h=placed(); g.run("set %s EnemyHealth.douseMult 2"%h,"set %s EnemyHealth.Health 8"%h,"call %s EnemyHealth.Burn"%h)
r.until("its body",lambda:any("Dummy" in q for q in dummies()),25); time.sleep(1); b=[q for q in dummies() if "Dummy(Clone)  " in q]; show(b)
for q in b: g.run("set %s Transform.position 642,92.9,-693"%re.search(r"#-?\d+",q).group(0),errors_ok=True)
g.run("wait 0.5"); pic("bG-before"); show(*["\n   "+q for q in drawn()]); x.watch(r,"e2e-fireB"); time.sleep(2); pic("bG-2"); show(x.get(r,"_clock.T"),*["\n   "+q for q in drawn()]); x.leave(r); pic("bG-after")
