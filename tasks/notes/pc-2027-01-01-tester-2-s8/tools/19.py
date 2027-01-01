show([l[:260] for l in r.said(0).splitlines() if "istart3" in l][-6:])
d=(e2e.CONFIG/"segments"); show([p.name for p in d.iterdir()][:20] if d.is_dir() else "")
for p in d.rglob("*"):
    if p.is_file() and p.suffix in (".txt",".ini",".cfg",".seg","") :
        t=p.read_text(encoding="utf-8",errors="replace"); i=t.find("e2e-s8-istart3")
        if i>=0: show(p.name,t[max(0,i-30):i+380]); break
