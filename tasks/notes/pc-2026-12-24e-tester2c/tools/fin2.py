from lib import *
m=t.log.mark()
for x in G.run("get static:LocalPlayer ActiveAreaInfo._currentCave","get static:LocalPlayer ActiveAreaInfo._isInCaves","call static:LocalPlayer ActiveAreaInfo.SetCurrentCave NotInCaves","wait .5","call static:LocalPlayer ActiveAreaInfo.SetCurrentCave Cave02","wait 1","shot fin1",errors_ok=True): print(x.cmd,x.lines[:2],x.error)
try: t.log.wait(r"Replay runner: the run recorded.*",m,15,"finish")
except Exception as x: print(x)
time.sleep(6)
print("\n".join(l[25:360] for l in t.log.since(m).splitlines() if not re.search(r"Bridge #|Perf|Frame|cameras",l))[:6000])
