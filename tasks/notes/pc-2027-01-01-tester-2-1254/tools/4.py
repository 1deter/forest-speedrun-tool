AT=(545.0,55.0,-13.0)
C5=r.shared("05_clock_start")
def prep(r):
    g.run("tp 545 56 -13 270","wait 2",*S.tilt(14),"wait 1"); rd("before the capture"); pic("s1-before"); return ["tp 545 55 -13 270"]
mk=r.mark()
C5.make_state(r,SID,AT,prepare=prep,narrow=True)
show([l[:400] for l in r.said(mk).splitlines() if "sleep" in l.lower() or "apture" in l][-4:])
import gzip
p=e2e.CONFIG/"savestates"/"segments"/(SID+".fosave"); d=p.read_bytes(); d=gzip.decompress(d) if d[:2]==b"\x1f\x8b" else d
t=d.decode("utf-8","replace"); i=t.find("sleepers"); show(len(t),i,t[i-20:i+900] if i>=0 else "")
