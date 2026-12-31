t=r.said(m00); show("errors",len([l for l in t.splitlines() if "Exception" in l or "[Error" in l]),*["\n  "+l[:220] for l in t.splitlines() if "Exception" in l or "[Error" in l][:15])
show("warnings",*["\n  "+l[:200] for l in t.splitlines() if "[Warning" in l][:20])
show("perf",*["\n  "+l.split("] ",1)[-1][:170] for l in t.splitlines() if "Perf (30 s)" in l])
