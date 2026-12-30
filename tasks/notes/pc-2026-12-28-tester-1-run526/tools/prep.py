import sys; sys.path.insert(0,"scripts")
import round_site, e2e, game_root
v={("Site","Token"):"",("Site","TokenSite"):"",("Site","SpeedrunKey"):"",("Site","LinkedName"):"",("Site","SendPerformance"):"false",("Site","SendProblems"):"false",("Site","SendRuns"):"false",
("Site","SendRunAttempts"):"false",("Site","SpeedrunSend"):"false",("Site","HeldProblemsOffered"):"false",("Site","Url"):"http://127.0.0.1:1",
("Display","BorderlessWindowed"):"false",("Diagnostics","TestBridge"):"true",("Runs","RecordActors"):"true",("Network","CheckAtStartup"):"false",("Network","RefreshAutomatically"):"false",("Network","TestVersions"):"false"}
t=e2e.CFG.read_text(encoding="utf-8-sig"); e2e.CFG.write_text(round_site.with_values(t,v),encoding="utf-8")
sec=""
for l in e2e.CFG.read_text(encoding="utf-8").splitlines():
    if l.startswith("["): sec=l.strip("[]")
    k=l.split("=")[0].strip()
    if (sec,k) in v: print(sec,k, ("set" if l.split("=",1)[1].strip() else "empty") if k in("Token","SpeedrunKey","TokenSite","LinkedName") else l.split("=",1)[1].strip())
print("unfit:",game_root.unfit_settings(str(e2e.GAME_ROOT)))
