from ob import *
"""x_ro.py: fresh slot 5, run O set as the comparison by hand (the bridge), nothing put up"""
M="OverlayPlugin._host._modules[practicerun]"; ID="newgame-e2e-new-game"; m=t.log.mark()
if not e2e.in_game(G): e2e.load_slot(t,5)
F=str(sorted((e2e.CONFIG/"runs"/ID).glob("*100.588*"))[-1]).replace("\\","/")
R("set static:Cheats GodMode true","set static:Cheats NoEnemies true","tab close","select "+ID)
R("call static:System.Reflection.Assembly LoadFrom "+D+"ref/out/Rf1.dll","set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear")
R("go "+ID,"wait 1","call %s %s._timer.AbortRun"%(P,M),"wait .5"); b=R("call static:Rf1 Cmp "+F)[0]; print(b.lines[:1],b.error)
R("wait 1.5","tp -578.3 131 1460 0","wait .6","tp -578.3 131 1438.6 0","wait .6")
E=lambda:float(str(G.get(P,M+"._timer.Run.Recorder.Elapsed")).split()[0])
R(probe("Stand",650,-690,0)); print("t",E())
while 0<E()<24: time.sleep(.3)
n=[]
for i,(x,y,z,w,p) in enumerate([(650,102,-698,0,30),(640,100,-702,0,20),(656,98,-698,0,10),(650,104,-690,0,35)]):
    R("tp %.2f %.2f %.2f %.0f"%(x,y,z,w),"set camera Transform.localEulerAngles %.0f,0,0"%p,"wait .15","shot o%d"%i,"wait .3"); n.append("o%d"%i)
R(probe("Drawn",650,-683,34,D+"out/o.txt")); sheet(n,2); print("t",E())
print("\n".join(l[25:250] for l in t.log.since(m).splitlines() if "Bridge #" not in l and re.search("building|xception|omparison|finished",l))[-1500:])
