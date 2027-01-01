mk0=r.said(0); show("start errors",[l[:200] for l in mk0.splitlines() if "[Error" in l or "Exception" in l][:6])
g.run("release all","set static:Cheats GodMode true","set static:Cheats NoEnemies false","restore ql26 load","wait 2",errors_ok=True,timeout=300); g.run("tp -553 -2.6 844","wait 6",errors_ok=True,timeout=60); world("cave after a Full load of ql26")
