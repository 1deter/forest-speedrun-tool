import subprocess
t0=time.time(); e0=11.91; PR="call static:ForestOverlay.Game.SoundProbe "
def key(c,h=0.06):
    if u.GetForegroundWindow()!=hw: SI.bring_to_front()
    SI.key(c,False); time.sleep(h); SI.key(c,True)
mk=sb.show(r,"e2e-r40-walk"); sb.view(r,"FirstPerson")
pf="C:/ForestCopies/mg/peak.txt"; pp=subprocess.Popen(["powershell","-NoProfile","-ExecutionPolicy","Bypass","-File","C:/ForestCopies/mg/peak.ps1",pf,"48"]); ev=[]
def jmp(k):
    g.run(*sb.stand(r,8.0)); g.run("wait 2.5",PR+"Begin"); ev.append((k+" jump",time.time())); jump(e0+10)
    if k=="J1":
        q=g.run("get static:ForestOverlay.Game.SoundProbe Paths","fields static:ForestOverlay.Game.SoundProbe",errors_ok=True); show([" ".join(a.lines)[:900] for a in q])
    g.run(PR+"End"); ev.append((k+" SPACE after a jump",time.time())); key(0x39); time.sleep(3); key(0x39); time.sleep(0.6)
jmp("J1")
# the same place reached by playing: the sounds there, without a x10
g.run(*sb.stand(r,18.5)); g.run("wait 3"); key(0x39)
while float(x.get(r,"_clock.T"))<e0+9.95: time.sleep(0.01)
key(0x39); time.sleep(1.5); ev.append(("P SPACE after playing there",time.time())); key(0x39); time.sleep(3); key(0x39); time.sleep(0.5)
jmp("J2"); pp.wait()
P_=[tuple(map(float,l.split())) for l in open(pf)]
for n,t in ev: show(n,[round(max([p for c,p in P_ if t+0.25*i<=c<t+0.25*(i+1)] or [-1]),3) for i in range(-2,12)])
x.leave(r); r.unwind(); show(errs(mk)[:4],round(time.time()-t0))
