# extract per-sample cannibal info from P12 sample files -> cache json
import json,glob,os,sys
def load(f):
    out={"file":os.path.basename(f)}
    with open(f,encoding="utf-8") as fh:
        for line in fh:
            if '"reason"' not in line[:200] and '"what"' not in line[:60] and '"schema"' not in line[:60]:
                continue
            d=json.loads(line)
            if "schema" in d:
                out["side"]=d.get("side"); out["path"]=d.get("path"); out["load_index"]=d.get("load_index"); out["load_s"]=d.get("load_s")
            elif "what" in d:
                if d["what"] in("planecrash","control"):
                    out[d["what"]]=d["detail"]; out[d["what"]+"_since"]=d["since_load"]
                    out[d["what"]+"_frame"]=d.get("frame")
                elif d["what"]=="scene_loaded":
                    out.setdefault("scenes",[]).append((d["detail"],d["since_load"]))
            elif d.get("reason") in("control+5","control+35"):
                r=d["reason"]
                ed=d.get("enemy_detail") or {}
                c=ed.get("controller") or {}
                cs=[]
                for x in ed.get("cannibals") or []:
                    cs.append({"name":x["name"],"dist25":x["dist25"],"type":x["type"],"kind":x["family_kind"],"fsm":x.get("fsm"),"active":x["active"]})
                out[r]={"n":len(cs),"cannibals":cs,"ctrl":{k:c.get(k) for k in("numActiveSkinnySpawns","numActiveSpawns","numActiveCannibals","spawnCounter","count","mostCommonArea","startDelay","firstTimeSetup","skipInitialDelay","worldMutantsActive")},
                        "allSleeping":(c.get("allSleepingSpawns") or {}).get("n"),"allWorld":(c.get("allWorldSpawns") or {}).get("n"),
                        "allSkinny":(c.get("allSkinnySpawns") or {}).get("n"),
                        "sm":ed.get("spawn_manager"),"families":ed.get("families"),"random":d.get("random"),
                        "player":d.get("player"),"frame":d.get("frame"),"game_time":d.get("game_time"),"since_load":d.get("since_load"),
                        "census_mutantAI":((d.get("census") or {}).get("by_type") or {}).get("mutantAI"),
                        "cells":((d.get("cells") or {}).get("mutantAI")),
                        "greebles":{k:v for k,v in (d.get("greebles") or {}).items() if k in("visible","slots","drawn","active")},
                        "trees":((d.get("census") or {}).get("by_type") or {}).get("TreeHealth")}
    return out
if __name__=="__main__":
    src=sys.argv[1]; dst=sys.argv[2]
    res=[]
    for f in sorted(glob.glob(os.path.join(src,"**","*.jsonl"),recursive=True)):
        if "p12-drive" in f or "-P12" not in f: continue
        try:
            o=load(f); o["dir"]=os.path.basename(os.path.dirname(f)); res.append(o)
        except Exception as e:
            print("ERR",f,e)
    json.dump(res,open(dst,"w"))
    print(len(res),"samples ->",dst)
