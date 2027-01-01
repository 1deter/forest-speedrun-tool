x=r.shared("replays"); f=x.first(r)
show([ (q.lines[:3],q.error) for q in g.run("status","get player Transform.position",errors_ok=True)]); show([l[:200] for l in r.said(0).splitlines()[-400:] if "istart" in l or "item" in l.lower() and "Bridge #" not in l][-8:])
p=e2e.CONFIG/"segments.txt"
import glob
for q in glob.glob(str(e2e.CONFIG/"segments*")): 
    try:
        d=open(q,encoding="utf-8").read(); i=d.find("e2e-s8-istart2"); show(q[-30:],d[max(0,i-20):i+420] if i>=0 else "-")
    except Exception as e: show(q[-30:],e)
