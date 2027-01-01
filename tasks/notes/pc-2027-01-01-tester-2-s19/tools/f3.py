g.run("call static:UnityEngine.Screen SetResolution 1920 1080 false","wait 2"); show([g.get("static:UnityEngine.Screen",q) for q in ("width","height")])
q=r.mark(); b_=g.run('call %s.ShowAt NotDone "RUN PAGE NOT OPENED" "sending runs is off" settings Settings 2 row.general.runs'%u_,"wait 0.5",errors_ok=True); show([x_.error for x_ in b_]); pic("f3-notice")
import subprocess
g.run("call static:UnityEngine.Time get_time"); import sendinput as SI2
SI2.key(0x2a,False); time.sleep(0.1); SI2.key(0x2b,False); time.sleep(0.06); SI2.key(0x2b,True); time.sleep(0.05); SI2.key(0x2a,True); g.run("wait 0.3"); pic("f3-lit"); g.run("wait 3"); pic("f3-later"); show([l.split("] ",1)[-1][:120] for l in r.said(q).splitlines() if "Bridge" not in l][:8])
