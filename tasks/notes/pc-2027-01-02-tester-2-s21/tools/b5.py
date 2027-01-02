# T-1226 step 7, sounds: what starts while the same replay plays (each with its place), and the level of the game's own sound before WATCH, in the replay, after ESC
import subprocess,os
from game_root import game_pids
METER=str(e2e.ROOT/"tasks/notes/pc-2026-12-30-tester-1-gate533b/tools/meter.ps1"); MO=str(r.folder/"met.txt")
def near_ev(tag):
    q=g.run(PR%"Report",*["get static:ForestOverlay.Game.SoundProbe Paths.%s[%d]%s"%a for k in range(12) for a in (("keySlots",k,""),("valueSlots",k,".Count"),("valueSlots",k,".Last"))],errors_ok=True)
    show(tag," ".join(q[0].lines)[19:60],[[y.error or S.value(y) for y in q[1+3*k:4+3*k]] for k in range(12) if not q[1+3*k].error and "null" not in (S.value(q[1+3*k]) or "null")])
pid_=list(game_pids(r"C:\ForestCopies\2")); show("pids",pid_)
if os.path.exists(MO): os.remove(MO)
mt=subprocess.Popen(["powershell","-NoProfile","-ExecutionPolicy","Bypass","-File",METER,"-target",str(int(str(pid_[0]))),"-ms","62000","-out",MO]); time.sleep(2); tm={}
def at_(n): tm[n]=time.time()
g.run("set static:Cheats NoEnemies true","wait 1"); at_("own a"); g.run("wait 7"); at_("own b")
mk=S.show(r,"t1226-life"); S.view(r,"FirstPerson"); g.run(*S.stand(r,o7["at"]["y0"]["t"]-1)); g.run("wait 2"); at_("paused a"); g.run("wait 1.5"); at_("paused b")
g.run(PR%"Begin","call %s._clock.TogglePause"%RC,"wait 1"); at_("replay a"); g.run("wait 13"); at_("replay b"); S.hold(r); near_ev("REPLAY"); g.run(PR%"End","wait 1",PR%"Begin"); at_("esc"); x.leave(r); at_("esc done"); g.run("wait 8"); at_("end"); near_ev("AFTER ESC"); g.run(PR%"End")
mt.wait(60); raw_=open(MO).read(); w_=[tuple(map(float,l.split())) for l in raw_.splitlines() if re.match(r"\d+\.\d+ \d",l)]; show("meter",len(w_),raw_[:80] if not w_ else "")
def lev(a,c): v=sorted(y for t,y in w_ if a<=t<c); return (round(v[len(v)//2],4),round(v[-1],4)) if v else None
for n in ("own","paused","replay"): show(n,"median, peak",lev(tm[n+" a"],tm[n+" b"]))
show("after ESC was pressed, by half seconds (s, median, peak)",[(k/2,)+(lev(tm["esc"]+k/2,tm["esc"]+k/2+.5) or ()) for k in range(0,20)],"left the replay after",round(tm["esc done"]-tm["esc"],2)); show(errs(mk))
