from cl import *
LPI="static:TheForest.Utils.LocalPlayer Inventory"; amt=lambda i: re.search(r"returned (-?\d+)",R(["call %s.AmountOf %d true"%(LPI,i)]) ).group(1)
STAT=lambda: [G("static:TheForest.Utils.LocalPlayer Stats."+a)[:6] for a in ("Health","Energy","Fullness","Thirst")]
if __name__=="__main__":
    R(["set static:Cheats GodMode true","set static:Cheats NoEnemies true"])
    run("checkday",wait=.4,n="y1")
    run("goto 1204 38 -560",wait=2.5); S("y2",w=600); run("cavelight on",wait=.8,n="y3"); run("cavelight off",wait=.8,n="y4")
    print("stick",amt(57)); run("give stick 5",wait=.4,n="y5"); print("stick",amt(57)); run("give stick 50",wait=.3); print(amt(57)); run("give stick 5",wait=.4,n="y6"); print(amt(57)); run("remove stick 2",wait=.3); print(amt(57))
    print("axe",amt(80)); run('give "plane axe"',wait=.3); print(amt(80)); print("rope",amt(54)); o(); t("rope"); C("y7"); key("50"); e(); time.sleep(.3); print("rope",amt(54),OP(),repr(T())); x()
    run("remove dynamite",wait=.3); C("y8"); x()
    LG("xception"); jo(["y1b","y2","y3b","y4b","y5b","y6b","y7","y8"],cols=3,w=500)
