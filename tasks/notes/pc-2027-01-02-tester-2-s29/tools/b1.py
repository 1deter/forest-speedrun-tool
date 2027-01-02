g.run("set static:Cheats GodMode true","set static:Cheats NoEnemies true"); b.clean(r)
def go(r_,out): g.run("tp 640 95.1 -660 0","wait 3")
OO=S.film(r,"e2e-s29-bird",[(1.5,go,None),(0,land,None),(0,("wait 0.5",),"end")],state={"hands":True})
show("readings",len(LB["tr"]),LB["tr"][-3:]); show("tries",LB.get("try")); show("ok",LB.get("ok")); show({k:v["t"] for k,v in OO["at"].items()})
