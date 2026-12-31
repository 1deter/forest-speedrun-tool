import json,glob
o=json.loads(open(sorted(glob.glob("tests/e2e/reports/round35-*/e2e-t450a.json"))[-1]).read())
def lie(): return {(k,h):p for k,h,p in loose(30)}
def near_same(tag,a,b): show("BEFORE WATCH / AFTER LEAVING",tag,"SAME" if set(a)==set(b) and all(e2e.dist(a[k],b[k])<=.1 for k in a) else "**DIFFERENT**",*["\n  %s %s: %s -> %s"%(k[0],k[1],a.get(k),b.get(k)) for k in sorted(set(a)|set(b))])
def rep2(tag,still=False):
    if still: g.run("tp 655 95.1 -693 270","wait 1")
    a=lie(); m=r.mark(); s.show(r,S); t=o["at"]["stand"]["t"]; s.view(r,"FirstPerson"); g.run(*s.stand(r,t)); pic(tag+"-eyes"); check(tag+", in the replay"); show("all within 30 m in the replay",list(lie()))
    s.view(r,"Free"); g.run(*s.stand(r,t)); g.run(CAM%(643.8,95.6,-692.6,38,90),"wait 0.5"); pic(tag+"-front"); g.run(CAM%(647.2,96.6,-692.4,85,270),"wait 0.5"); pic(tag+"-top")
    x.leave(r); near_same(tag,a,lie()); show("LOG",*["\n  "+l for l in seen(m)])
