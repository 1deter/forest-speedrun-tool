"""traj.py: WATCH the beach run in the trajectory view: the stretch's clearance at three times, shots"""
import b
S="s-28a000000009"; M="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"; P="call static:RD605"
L=["select "+S,"restart "+S,"waitidle 20","wait 1","call %s.ToggleReplayCamera"%M,"waitidle 20","wait 1",P+"Rep View Trajectory"]
for i,w in enumerate((1.5,3,3)): L+=["wait %s"%w,P+"Li Line path C:/ForestCopies/t32/out/path%d.txt"%i,P+"Rep State","shot tj%d"%i]
L+=["wait .3",P+"Rep View Chase","wait 1","shot tj3","wait .3","call %s.ToggleReplayCamera"%M,"waitidle 20","wait 1","player"]
for c,r in b.run("\n".join(L),55):
    t=" / ".join(r)
    if "Li " in c or "State" in c or c=="player" or "rror" in t: print(c[-30:],t.split("returned")[-1][:330])
