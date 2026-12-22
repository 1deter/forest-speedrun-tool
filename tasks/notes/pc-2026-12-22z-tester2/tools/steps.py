"""steps.py <n> rec4|s4|s5q|s5r|s7|s8 : PR 119 T-1152 steps 4, 5, 7, 8"""
import b,sys,glob,os,shutil,time
n,k=sys.argv[1:3]; P="call static:RD"+n; E=P+"Ew "; M="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"; C="s-17a000000002"; F="s-16a000000001"; D="C:/ForestCopies/t23/runs/"
end="call %s.ToggleReplayCamera"%M; W=P+"Rep Watch "
R=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\runs"
L=["set static:Cheats GodMode true","setting game.enemies RESPAWN"]; st=[P+"Rep State",P+"En Brief"]
old=set(glob.glob(R+r"\**\*.run",recursive=True))
if k=="rec4": L+=["restart "+C,"wait 3","tp 1285.5 -70 608 90","wait 2","tp 650 96 -693 0","wait 4","player","shot r4a","tp 1281.83 -20 607.93 90","wait 2","player",P+"Tr Info"]
if k=="s4": L+=["restart "+C,"wait 3",E+"Tag p",E+"On s4",W+D+"h4.run "+C,"wait 3",E+"Tag m0","wait 5","shot s4a","player"]+st+["wait 3",E+"Tag m",end,"wait 0.5",E+"Tag e",E+"Diff m e",E+"Diff p e"]+st+["wait 6",E+"Tag l",E+"Diff e l","shot s4b","player",E+"Off"]
if k=="s5r": L+=["restart "+C,"wait 3",E+"Tag p",E+"On s5r",W+D+"hcave.run "+C,"wait 4"]+st+["restart "+C,"wait 0.3","shot s5a"]+st+["wait 3",E+"Tag e",E+"Diff p e","wait 8",E+"Tag l",E+"Diff e l"]+st+["shot s5b",E+"Off"]
if k=="s5q": L+=["restart "+C,"wait 3","capture s5q","waitidle 30",E+"Tag p",E+"On s5q",W+D+"hcave.run "+C,"wait 4"]+st+["restore s5q","waitidle 30","wait 0.3","shot s5c"]+st+["wait 2",E+"Tag e",E+"Diff p e","wait 8",E+"Tag l",E+"Diff e l"]+st+["shot s5d",E+"Off"]
if k=="s7": L+=["restart "+C,"wait 3",E+"On s7",E+"Tag p","tp 1285.5 -70 608 90","wait 10",E+"Tag l",E+"Diff p l","shot s7","tp 1281.83 -20 607.93 90","wait 1"]+st+[E+"Off"]
if k=="s8": L+=["restart "+F,"wait 8",E+"Tag p",E+"On s8",W+(glob.glob(R+r"\s-7e572a000001\*.run")[0].replace("\\","/"))+" s-7e572a000001","wait 6","shot s8",E+"Tag m"]+st+[end,"wait 0.5",E+"Tag e",E+"Diff m e",E+"Diff p e"]+st+[E+"Off"]
for c,r in b.run("\n".join(L),100):
    r=[x for x in r if not x.startswith("ok (") and "__done" not in x and "screenshot" not in x]
    if c.startswith(("wait","shot","echo","set")) or "Tag" in c or not r: continue
    print(c.split("RD"+n)[-1][-40:],"|"," / ".join(r).split(" returned ")[-1][:330])
if k=="rec4":
    time.sleep(1.5)
    for f in sorted(set(glob.glob(R+r"\**\*.run",recursive=True))-old): print(f,os.path.getsize(f)); shutil.copy(f,D+"h4.run")
