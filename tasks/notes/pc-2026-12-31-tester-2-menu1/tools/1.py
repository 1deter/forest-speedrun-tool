import re
t0=time.time()
for k in e2e.CFG.read_text(encoding="utf-8-sig").splitlines():
    if re.match(r"(?i)\s*(\S*(token|key|upload|address|url|send)\S*)\s*=",k) and re.search(r"(?i)token|upload|address|url|send|apikey",k.split("=")[0]):
        n,v=k.split("=",1); show(n.strip(), ("empty" if not v.strip() else "set") if re.search("(?i)token|key",n) else v.strip()[:60])
step("16_practice_spot","5")
show("seconds",round(time.time()-t0))
