f0=x.first(r)
def lg(m): return ["\n  "+l.split("] ",1)[-1][:230] for l in r.said(m).splitlines() if re.search(r"drop|remade|pickup|Pickup|club|Club|estore",l) and "Bridge" not in l][:14]
show("now",alldrops(),"holding",f0.holding(g))
for i in range(2):
    m=r.mark(); g.run("release all","restart "+S3,timeout=300); r.until("wait",lambda:f0.holding(g),60); g.run("wait 1"); show("restart",i,alldrops(),*lg(m)); pic("n8-%d"%i)
m=r.mark(); t0=time.time(); g.run("restore %s-src load"%S3,timeout=300); r.until("in the world",lambda:e2e.in_game(g),90); time.sleep(2); r.cheats(GodMode=True,NoEnemies=True); show("full load",alldrops(),*lg(m))
for i in range(2):
    m=r.mark(); g.run("restart "+S3,timeout=300); r.until("wait",lambda:f0.holding(g),60); g.run("wait 1"); show("restart after the full load",i,alldrops(),*lg(m))
