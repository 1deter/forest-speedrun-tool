"""hurt.py <n> cave|surf: god mode off: is the runner hit in WATCH, what enemy sounds play (Snd), 6 s plain control first"""
import b,sys
n,k=sys.argv[1:3]; P="call static:RD"+n; S={"cave":"s-17a000000002","surf":"s-16a000000001"}[k]; M="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"
L=["setting game.enemies RESPAWN","set static:Cheats GodMode true","restart "+S,"wait 6",P+"Snd On","wait 6","restart "+S,"wait 1","set static:Cheats GodMode false",P+"Hf Hp",P+"Ew On hurt_"+k,P+"Rep Watch C:/ForestCopies/t23/runs/h%s.run %s"%(k,S),"wait 3","shot hu_"+k,"wait 6",P+"Hf Hp","call %s.ToggleReplayCamera"%M,"set static:Cheats GodMode true",P+"Snd Off",P+"Ew Off"]
for c,r in b.run("\n".join(L),80):
    if "RD"+n in c and "Rep" not in c: print(c.split("RD"+n)[-1][:12],"|"," / ".join(r)[:1900])
