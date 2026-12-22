"""surf4.py <n> [reps]: surface replays one after another; frames with a live enemy drawn, enemies back on and in place"""
import b,sys
n=sys.argv[1]; reps=int(sys.argv[2]) if len(sys.argv)>2 else 4; P="call static:RD"+n; E=P+"Ew "; S="s-16a000000001"; M="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"
L=["set static:Cheats GodMode true","setting game.enemies RESPAWN","restart "+S,"wait 9",E+"Tag plain"]
for i in range(reps): L+=[E+"On surf%d"%i,P+"Rep Watch C:/ForestCopies/t23/runs/hsurf.run "+S,"wait 7.5",E+"Tag m",P+"En Brief","call %s.ToggleReplayCamera"%M,"wait 0.3",E+"Tag e",E+"Diff m e",E+"Diff plain e",P+"En Brief","shot sf%d"%i,"wait 0.6",E+"Off"]
for c,r in b.run("\n".join(L),110):
    if "RD"+n in c and not "Tag" in c and not "Watch" in c and not "On surf" in c: print(c.split("RD"+n)[-1][:18],"|"," / ".join(r).split(" returned ")[-1][:300])
