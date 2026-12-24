from z import *; import shutil,re
if on(): R('call %s %s.EndReplayCamera "turned off" PutBack'%(P,M),"wait 1.5")
SEG=e2e.CONFIG/"segments"/"zoff.txt"
SEG.write_text("[segment]\nid       = newgame-e2e-new-game\nname     = e2e official\ncategory = e2e\nspawn    = -578.30 130.55 1438.61 0.00 0.00\nstart    = zone -578.30 130.55 1438.61 3.00\nend      = event cave-enter\nsplit    = Finish\n")
R("call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload")
A="OverlayPlugin._host._modules[practice]._library.All"; n=int(g(A+".Count"))
i=next(k for k in range(n) if g("%s[%d].Id"%(A,k))=="newgame-e2e-new-game")
r=re.search(r'"([0-9a-f]{8})"'," ".join(R("call %s %s[%d].RouteFingerprint"%(P,A,i))[0].lines)).group(1)
d=e2e.CONFIG/"runs"/"newgame-e2e-new-game"; h=Path("C:/ForestCopies/t67/held"); h.mkdir(exist_ok=True)
for f in d.glob("*.fpk"): shutil.move(str(f),h/f.name)
b=Path("C:/ForestCopies/t67/site1.run").read_bytes(); old=re.search(rb"route\|([0-9a-f]{8})",b); print("route",old.group(0),r)
(d/"20261224_123647_48.403.run").write_bytes(b.replace(old.group(0),b"route|"+r.encode()))
CL="OverlayPlugin._host._modules[commandline]"
m=mark(); q=R("tab close","select newgame-e2e-new-game","wait 1",'call %s %s.Execute "watch e2e official" true'%(P,CL),"wait 2",timeout=60); print(q[3].lines[:2],q[3].error)
for _ in range(60):
    if on(): break
    time.sleep(.3)
print(on())
L=[("a",13.5),("b",24.3)]
for k,a in L: seek(a); R("set %s %s.Paused true"%(P,C),"set %s %s._tuck._until 9999999"%(P,M),"wait .8","shot wb"+k)
shot(*["wb"+k for k,_ in L]); sheet(["wb"+k for k,_ in L],"wb.jpg",1000,2); since(m,"xception|atch")
