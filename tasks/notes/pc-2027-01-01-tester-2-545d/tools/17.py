import json
R2=P.load_file(e2e.ROOT/"tests"/"rounds"/"02_clean_run.py","r2h"); k=r.mark(); R2.craft(r,R2.BOMB); r.until("the run's end",lambda: G("runresults","_resultsOpen")=="True",20); g.run("wait 1.5"); pic("17-fin")
al=r.log.since(0).splitlines(); show([l.split("] ",1)[-1][:260] for l in al if "Replay buildings" in l]); aid=None
import re
for l in r.said(k).splitlines():
    m_=re.search(r"a-[0-9a-f]{16}",l); aid=aid or (m_ and m_.group(0))
show("id",aid); fs=sorted((p for p in e2e.CONFIG.rglob("*") if p.is_file() and "ttempt" in str(p)),key=lambda p:p.stat().st_mtime)[-3:]; show([str(p.relative_to(e2e.CONFIG)) for p in fs])
for p in fs[::-1]:
    t=p.read_text("utf-8",errors="ignore")
    if "mark|" in t:
        show("LOG",p.name,[l for l in t.splitlines() if l.startswith("mark|")]); aid=aid or (re.search(r"a-[0-9a-f]{16}",p.name+t) or [None])[0]; break
if aid:
    rr=r.shared("run_report"); f=rr.on_site(r,aid); show("site",{x:f.get(x) for x in ("ended","status","verdict","time","category")}); c,t=r.site.http("GET","/api/attempts/%s/marks.txt"%aid,admin=True); show("marks.txt",c,t[:900])
    M=rr.marks(r,aid); show("keys",list(M)); show("buildings",[json.dumps(x)[:230] for x in M.get("buildings") or []])
