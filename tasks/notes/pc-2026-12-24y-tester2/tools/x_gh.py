from ob import *
"""x_gh.py: slot 5 fresh, second pass of t507-ghost with its best as the comparison; no buildings put up"""
M="OverlayPlugin._host._modules[practicerun]"; X,Z=650,-693; ID="t507-ghost"
if not e2e.in_game(G): e2e.load_slot(t,5)
m=t.log.mark()
R("set static:Cheats GodMode true","set static:Cheats NoEnemies true","tab close","call %s %s._timer.SelectComparison Best"%(P,M),"select "+ID,"go "+ID,"wait 2")
print("cfg",G.get(P,M+"._replayBuildingsCfg.Value"))
R("shot h0","tp %d 160 %d 0"%(X,Z),"wait .5",probe("Stand",X-4,Z-12,0),"wait 1","shot h1"); E=lambda:G.get(P,M+"._timer.Run.Recorder.Elapsed")
print("t",E())
while float(str(E()).split()[0])<15.8: time.sleep(.3)
print("t",E()); R("shot h2",probe("Stand",X,Z+8,0),"wait .8","shot h3",probe("Stand",X-12,Z+4,0),"wait .8","shot h4",probe("Stand",X+4,Z-8,0),"wait .8","shot h5",probe("Drawn",X,Z+10,30,D+"out/h.txt"))
sheet(["h0","h1","h2","h3","h4","h5"]); print("t",E())
print("\n".join(l[25:250] for l in t.log.since(m).splitlines() if "Bridge #" not in l and re.search("Replay|ghost|xception|omparison",l))[-2500:])
