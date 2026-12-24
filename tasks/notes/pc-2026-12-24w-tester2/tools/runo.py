from ob import *
m0=t.log.mark(); t0=time.time(); el=lambda:"%4.0f s"%(time.time()-t0)
U=G.mod("upload"); print([ (b.lines or [b.error])[0][:90] for b in R("set %s %s._attemptsOn.Value true"%(P,U),"set %s %s._enabled.Value true"%(P,U),"get %s %s._enabled.Value"%(P,U),"get static:ForestOverlay.Core.PracticePack Loaded")])
e2e.to_title(t); R("newrun e2e-new-game Normal",timeout=240); print(t.log.wait(r"Run mode: attempt \d+ started.*",m0,100,"start").group(0),el(),flush=True); time.sleep(1); m=t.log.mark(); dlls()
R("set static:Cheats GodMode false","set static:Cheats Creative false","set static:Cheats NoEnemies true"); R(probe("Stand",CX,CZ,0),"wait 2","set player PlayerStats.Health 100"); shotn=["b1","b2","b3","b4"]
houses(); put("Dock",672,375,6,8,True,12); R("shot b4"); print("built",el(),flush=True)
R("set static:Cheats NoEnemies false",probe("Stand",CX,CZ-8,0),"wait 1","set player PlayerStats.Health 100"); print(said(R("call static:Fp4 Enemy a amount_male=1 650 -689")[0])[:80])
n=0; e=time.time()+70
while time.time()<e and n<2:
    h=len(re.findall(r"hit-by-enemy \(",t.log.since(m)))
    if h>n: n=h; print("hit",n,el(),flush=True); R("set player PlayerStats.Health 100","shot h%d"%min(n,2))
R("set player PlayerStats.Health 100",probe("Stand",CX,CZ-60,0),"wait 5"); R(probe("Stand",CX,CZ-8,0),"set player PlayerStats.Health 4"); e=time.time()+60; dead=False
C="get static:TheForest.Utils.LocalPlayer ActiveAreaInfo._currentCave"; V="get static:TheForest.Utils.LocalPlayer Inventory.CurrentView"
while time.time()<e:
    b=R("wait .3",C)
    if "Cave02" in str(b[1].lines): dead=True; break
print("captured",dead,el(),flush=True)
if not dead: sys.exit(1)
time.sleep(3)
while "World" not in str(R(V)[0].lines) and time.time()<e+40: time.sleep(1)
print("awake",el(),flush=True); R("wait 2","shot c1","axis Vertical 1 1.5","wait 2","set player PlayerStats.Health 100")
R("call static:Go1 To -186.83 53.45 1011.40 37.8","wait .5","axis Vertical 1 3","wait .8","press Take","wait .8","press Take","wait .8","press Take","wait 7","shot c2"); print("after walking out",R(C)[0].lines,G.pos(),el(),flush=True)
R("axis Vertical 1 3","wait 3.5","shot c3"); print(G.pos())
R(probe("Stand",-179.5,1015.6,217.8),"wait 1","axis Vertical 1 3","wait 1.2","press Take","wait .8","press Take","wait .8","press Take","wait 7","shot c4")
try: print(t.log.wait(r"Replay runner: the run recorded.*",m,20,"finish").group(0)[:300])
except Exception as x: print(x)
time.sleep(8); open(D+"out/runO.log","w",encoding="utf-8").write(t.log.since(m0)); print(el())
sheet(["b1","b2","b3","b4","h1","h2","c1","c2","c3"])
