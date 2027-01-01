show("replay on",x.on(r)); 
if x.on(r): show("in it",potinfo(),BB.of(r,"Cook",*FA)[:3],BB.of(r,"Fire2",*FA)[:2]); pic("st-in"); x.leave(r)
g.run("wait 2"); show("after",potinfo(),BB.of(r,"Cook",*FA)[:3],BB.of(r,"Fire2",*FA)[:2],"here",x.here(r)); view_(); pic("st-after"); print("\n".join(l[:210] for l in open("C:/ForestCopies/2/BepInEx/LogOutput.log",encoding="utf-8",errors="replace").read().splitlines()[-400:] if "Bridge #" not in l)[-3500:])
