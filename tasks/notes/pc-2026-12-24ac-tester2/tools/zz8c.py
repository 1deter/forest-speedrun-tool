from ob import *
"""zz8c.py: buildings near, leave the replay, title, load again, buildings near; then RECORD and a wall at once"""
M="OverlayPlugin._host._modules[practicerun]"
def near(tag):
    o={}
    for ty in ("PrefabIdentifier","WallArchitect","WallChunkArchitect","Craft_Structure","FloorArchitect"):
        o[ty]=sorted(re.sub(r"^#-?\d+ +|  [\d.]+ m.*","",l) for l in R("type %s 5000 all"%ty)[0].lines if l.startswith("#"))
    print(tag,{k:len(v) for k,v in o.items()},flush=True); return o
def logs(m): print("\n".join("  "+l[:230] for l in t.log.since(m).splitlines() if "Bridge #" not in l and re.search(r"Replay build|getting ready|placed at|built at|Recording: (started|done)|xception|Load \d+ finished",l)))
def rec(tag):
    R("call %s %s.ToggleRecording"%(P,M)); print("rec",G.get(P,M+".Recording")); put("WallEx",634,-676,8,9,True,9); R("shot %s1"%tag,"call %s %s.ToggleRecording"%(P,M))
if ARG[0]=="again":
    if G.get(P,M+"._camOn")=="True": R("call %s %s.ToggleReplayCamera"%(P,M),"wait 1")
    R("shot e0"); a=near("before the title"); m=t.log.mark(); e2e.to_title(t); R("shot e1"); e2e.load_slot(t,5); R("wait 1","shot e2"); b=near("loaded again")
    for k in b: print(k,"new since:",[x for x in b[k] if x not in a[k]][:6],"gone:",[x for x in a[k] if x not in b[k]][:6])
    sheet(["e0","e1","e2"],3,"again.jpg"); logs(m)
else:
    m=t.log.mark(); e2e.load_slot(t,5); rec("f"); near("after"); logs(m); R("tab close","shot f2"); sheet(["f1","f2"],2,"fresh.jpg")
