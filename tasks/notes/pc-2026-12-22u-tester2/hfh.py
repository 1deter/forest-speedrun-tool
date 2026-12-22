"""hfh.py <n> <spot> <enemy name> <movers>: can a parts-off enemy hurt the player who stands in it? then the same with it live"""
import b,sys
n,sp,nm,mv=sys.argv[1:5]; E="call static:RD%sHf "%n
L=["set static:Cheats GodMode true","setting game.enemies RESPAWN","restart "+sp,"wait 3",E+"Keep true",E+"SetKin true",E+"OffB "+mv,E+"To %s 1.2"%nm,"wait 0.3","set static:Cheats GodMode false","set static:TheForest.Utils.LocalPlayer Stats.Health 100",E+"Hp","shot hh1","wait 8",E+"Hp",E+"Cmp off","shot hh2",E+"OnB","wait 6",E+"Hp","shot hh3","set static:Cheats GodMode true",E+"Cmp on6s"]
for c,r in b.run("\n".join(L),60):
    r=[x for x in r if not x.startswith("ok (") and "screenshot" not in x and "__done" not in x]
    if c.startswith(("call","set static:Ch")): print(c[-22:],"|"," / ".join(r)[:420])
