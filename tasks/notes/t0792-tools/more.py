import sys,time,re,json
import br, exp
from t791 import relaunch, G, NG, val
TL=["get static:Clock planecrash","get static:UnityEngine.Time timeSinceLevelLoad","get static:TheForest.Utils.LocalPlayer FpCharacter.enabled","get static:UnityEngine.Time timeScale","get player Transform.position.x"]
def timeline(tag,n,marker,pre=()):
    exp.path(tag,n)
    out=br.run(list(pre)+["newrun any-newgame-test Normal "+marker]+TL*520,timeout=240,save="%s-%d.out"%(tag,n))
    return tl_parse(out)
def tl_parse(out):
    rows=[]; cur={}
    for m in re.finditer(r"^(?:Transform\.|FpCharacter\.)?(planecrash|timeSinceLevelLoad|enabled|timeScale|position\.x) = (\S+)",out,re.M):
        k,v=m.group(1),m.group(2)
        cur[k]=v
        if k=="position.x": rows.append(dict(cur)); cur={}
    down=ctl=None; prev=None; sc=[]
    for r in rows:
        if "timeSinceLevelLoad" not in r: continue
        t=float(r["timeSinceLevelLoad"])
        if prev and prev.get("planecrash")=="True" and r.get("planecrash")=="False": down=(float(prev["timeSinceLevelLoad"]),t)
        if prev and prev.get("enabled")=="False" and r.get("enabled")=="True": ctl=(float(prev["timeSinceLevelLoad"]),t)
        if prev and prev.get("timeScale")!=r.get("timeScale"): sc.append((t,r.get("timeScale")))
        prev=r
    xs=[(float(r["timeSinceLevelLoad"]),r["position.x"]) for r in rows if "timeSinceLevelLoad" in r]
    return {"down":down,"control":ctl,"scale":sc,"rows":len(rows),"x_tail":xs[-1:] , "xs":xs}
if __name__=="__main__":
    kind,tag,n=sys.argv[1],sys.argv[2],int(sys.argv[3])
    relaunch()
    if kind=="fe":
        exp.tool(tag,n,sys.argv[4],pre=["set %s FlightExtra %s"%(NG,sys.argv[5])],nread=int(sys.argv[6]) if len(sys.argv)>6 else 4800)
        time.sleep(2); exp.final(tag,n)
    elif kind=="tl":
        r=timeline(tag,n,sys.argv[4],pre=sys.argv[5:])
        xs=r.pop("xs")
        # the x track over the last 3 game seconds before control
        if r["control"]:
            c=r["control"][1]; tr=[(round(t-c,2),x) for t,x in xs if c-3.2<=t<=c+0.6]
            step=max(1,len(tr)//40); r["x_track"]=tr[::step]
        print(json.dumps(r))
    G.close()
