"""creepy.py <n> replay|plain: STAY DEAD in the cave; the enemies' places for 30 s after a replay's end / after a plain RESTART, a player near the creepy"""
import b,sys
n,k=sys.argv[1:3]; P="call static:RD"+n; E=P+"Ew "; S="s-17a000000002"; M="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"
L=["set static:Cheats GodMode true","setting game.enemies STAY DEAD","restart "+S,"wait 3"]
if k=="replay": L+=[P+"Rep Watch C:/ForestCopies/t23/runs/hcave.run "+S,"wait 8","call %s.ToggleReplayCamera"%M]
L+=[E+"Tag a0"]+sum([["wait 10",E+"Tag a%d"%i,E+"Diff a%d a%d"%(i-1,i)] for i in (1,2,3)],[])+["shot cr_"+k,P+"Tr Info","player"]
for c,r in b.run("\n".join(L),100):
    if "Diff" in c or "Info" in c or c=="player": print(c[-14:],"|"," / ".join(r)[:420])
