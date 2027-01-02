# 2b by hand: five stones thrown by Fire1, near him, looking steeply down
SL=LP+" Inventory"; names=lambda: {re.match(r"\s*(#-?\d+)",l).group(1):l.strip()[:95] for w_ in ("Rock","rock") for l in g.run("find %s"%w_,errors_ok=True)[0].lines if "#-" in l and "player" not in l and "inactive" not in l}
g.run("release all","tp %.2f %.2f %.2f 270"%(LAND[0],LAND[1]+.3,LAND[2]),"wait 1",*S.tilt(35)); n0=names(); eq=S.equip(53); eq=(eq,) if isinstance(eq,str) else tuple(eq)
for i in range(5):
    g.run(*eq,"wait 1.2",errors_ok=True); hd=S.value(g.run("get %s.RightHand._itemId"%SL,errors_ok=True)[0]) if 1 else 0; g.run("press Fire1 6","wait 1.3"); show(i,"hand",hd,"bag",g.run(CNT0)[0].lines[0][-3:])
n1=names(); NEW={h:l for h,l in n1.items() if h not in n0}; show("new",len(NEW),list(NEW.values())[:12]); r.shot("m5"); crop(["m5"],"m5",(0,0,1,1))
