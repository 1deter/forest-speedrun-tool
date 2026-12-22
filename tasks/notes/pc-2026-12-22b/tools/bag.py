import re,sys,quick as q,hands2 as h
N=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\loving-ellis-b04b2a\tasks\notes\pc-2026-12-22b\pr107-bag-1c59cd33.txt"
from mk import mk
w=h.w; eq=h.eq; go=h.go; LP=h.LP
h.out=open(N,"a",encoding="utf-8"); SP=h.SP=open("SURF").read()
def say(s): print(s); h.out.write(s+"\n"); h.out.flush()
part=sys.argv[1]
if part=="a":
    say("counts after a clean restart (axe+lighter at capture): "+(q.bridge(["restart "+SP,w(3)]) and h.counts()))
    q.bridge([eq(57),w(1.5)]); say("the same with a stick pulled out: "+h.counts())
    for d in (.1,.3): h.case("axe+lighter out, stick pressed %.1f s in"%d,["restart "+SP,w(2.5),go(SP),w(d),eq(57)],25)
    for d in (.1,.3): h.case("stick out, axe pressed %.1f s in"%d,["restart "+SP,w(2.5),eq(57),w(1.5),go(SP),w(d),eq(80)],25)
if part=="b":
    q.bridge(["restart "+SP,w(2.5),eq(57),w(1.5)]); say("at the capture with a stick in hand: "+h.counts())
    s=mk("s12-stick",[],None); open("STICK","w").write(s)
    h.case("stick capture, clean restart",["restart "+s,w(2)],12)
    for d in (.1,.3): h.case("stick capture, axe pressed %.1f s in"%d,[go(s),w(d),eq(80)],25)
    for d in (.1,.3): h.case("stick capture, stick pressed %.1f s in"%d,[go(s),w(d),eq(57)],25)
if part=="c":
    q.bridge(["restart "+SP,w(2.5),"call %s Create.OpenBook"%LP,w(2),"shot bookcap0"]); say("at the capture with the book open: "+h.counts())
    b=mk("s12-book",[],None); open("BOOK","w").write(b)
    for i in range(2): h.case("book capture, restart #%d"%(i+1),["restart "+b,w(1.5)],15)
    q.bridge(["shot bookcap1","wait 1","restart "+SP,w(2.5)])
    GH="get %s Create.CreateMode"%LP
    q.bridge(["call %s Create.CreateBuilding HouseSmall"%LP,w(2),"shot bpcap0","wait 1"]); say("at the capture mid-blueprint: "+h.counts())
    e=mk("s12-bp",[],None); open("BP","w").write(e)
    for i in range(2): h.case("mid-blueprint capture, restart #%d"%(i+1),["restart "+e,w(1.5)],15)
    print(q.bridge([GH,"shot bpcap1","wait 1","call %s Create.CancelPlace"%LP,w(2),q.HELD,GH,"shot bpcap2","wait 1"])); print(h.counts())
if part=="r":
    for d in (.2,.3,.3,.45): h.case("axe+lighter out, stick pressed %.2f s in (repeat)"%d,["restart "+SP,w(2.5),go(SP),w(d),eq(57)],22)
if part=="d":
    GH=["get %s Create.CreateMode"%LP,"get %s Create._currentGhost"%LP]
    q.bridge(["restart "+SP,w(2.5),"call %s Create.OpenBook"%LP,w(2),"call %s Create.CreateBuilding LeafShelter"%LP,"call %s Create.CloseTheBook false"%LP,w(1.5)])
    g=lambda:" ".join(re.findall(r"= .*",q.bridge(GH)))
    say("mid-blueprint (LeafShelter): %s, held %s"%(g(),re.findall(r"\] (\d+)",q.bridge([q.HELD])))); say("at the capture: "+h.counts()); q.bridge(["shot bp-0","wait 1"])
    e=mk("s12-bp2",[],None); open("BP","w").write(e)
    for i in range(2): h.case("real mid-blueprint capture, restart #%d"%(i+1),["restart "+e,w(1.5)],12); say("   build mode, ghost: "+g())
    q.bridge(["shot bp-1","wait 1"])
