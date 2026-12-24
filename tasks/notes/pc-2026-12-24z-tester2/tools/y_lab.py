from ob import *
"""y_lab.py [load|look] x,y,z,yaw,pitch ...: loads the endgame scene as our restores do, from the ground; then looks at places in it"""
E="call static:ForestOverlay.Game.EndgameLoader "; m=t.log.mark()
if ARG[0]=="load":
    if 'NoLoad' not in os.environ: e2e.to_title(t); e2e.load_slot(t,5); dlls()
    R(*["set static:Cheats %s true"%c for c in ("GodMode","NoEnemies","InfiniteEnergy")])
    R("tab close"); print(R("tp 50.3 -383.0 1326 0","wait 2")[0].lines,G.pos()); q=R(E+'EnsureLoaded "endgame yes | scenes: endgame_streaming"')[0]; print(q.error or q.lines)
    for _ in range(25):
        if "True" in str(R(E+"Settled","wait .3")[0].lines): break
    print(R(E+"Settled")[0].lines)
n=[]
for i,a in enumerate(ARG[1:]):
    x,y,z,w,p=map(float,a.split(",")); k="q%d"%i; n.append(k); r=R("tp %s %s %s %s"%(x,y,z,w),"set camera Transform.localEulerAngles %s,0,0"%p,"wait 1.5","shot "+k,"get static:TheForest.Utils.LocalPlayer IsInEndgame"); print(G.pos(),r[0].lines,r[-1].lines)
if n: sheet(n)
print("\n".join(l[25:200] for l in t.log.since(m).splitlines() if "Bridge #" not in l and re.search("ndgame|sun post|xception",l))[-900:])
