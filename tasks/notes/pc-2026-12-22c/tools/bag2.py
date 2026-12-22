"""bag2.py <part>: bag counts after presses during a restore, against the counts read at the capture"""
import re,sys,os,quick as q,hands2 as h
from mk import mk
w,eq,go,LP=h.w,h.eq,h.go,h.LP
h.out=out=open(r"..\notes\pr107-bag-88a778ee.txt","a",encoding="utf-8"); part=sys.argv[1]
def say(s): print(s,flush=True); out.write(s+"\n"); out.flush()
def bag(): return tuple(int(q.num([l])) for l in q.bridge(h.COUNTS).splitlines() if "returned" in l)
AWAY="call %s Inventory.StashEquipedWeapon false"%LP; F="CAPS.txt"
caps=dict(l.split("|") for l in open(F).read().splitlines()) if os.path.exists(F) else {}
def spot(k,name):
    b=bag(); i=mk(name,[],None); caps[k]=i+" "+" ".join(map(str,b)); open(F,"w").write("\n".join("|".join(x) for x in caps.items())); say("CAPTURE %s %s: axe lighter stick %s, held %s"%(k,i,b,re.findall(r"\] (\d+)",q.bridge([q.HELD]))))
def cap(k): a=caps[k].split(); return a[0],tuple(map(int,a[1:]))
bad=0
def case(k,name,pre,d,key,n=20):
    global bad
    s,want=cap(k); pos=os.path.getsize(q.LOG)
    t=q.bridge((["restart "+s,w(2.2)] if pre is not None else [])+(pre or [])+([go(s),w(d),eq(key)] if key else ["restart "+s,w(1)])+["echo POLL"]+h.poll(n),150)
    got=bag(); ok=got==want; bad+=not ok
    held=re.findall(r"held at capture:[^\n]*",q.log_since(pos))
    say("%s %s | %s%s | bag %s want %s | hands %s"%("ok " if ok else "OFF",k,name," at %.2f s"%d if key else "",got,want,h.hands(t.split("\nPOLL",1)[1])))
    if not ok or not key: say("      log: %s"%(held[-1][:500] if held else "no held line"))
    ex=set(re.findall(r"[^\n]*Exception[^\n]*",q.log_since(pos)))
    for e in ex: say("      "+e[:300])
D=[.1,.2,.25]+[.3]*5+[.35,.4,.5]
if part=="caps":
    # axe + lighter in hand now
    spot("AXE","s13-axe"); q.bridge([eq(57),w(1.5)]); spot("STICK","s13-stick")
    q.bridge(["restart "+cap("AXE")[0],w(2.5)]); case("AXE","clean restart",None,0,None); case("STICK","clean restart",None,0,None)
if part=="a1": [case("AXE","stick key",[],d,57) for d in D[:6]]
if part=="a2": [case("AXE","stick key",[],d,57) for d in D[6:]]
if part=="b1": [case("STICK","axe key",[],d,80) for d in D[:6]]
if part=="b2": [case("STICK","axe key",[],d,80) for d in D[6:]]
if part=="c1":
    for d in (.25,.3,.4): case("AXE","own key, empty hands before",[AWAY,w(1.2)],d,80)
    for d in (.25,.3,.4): case("AXE","own key, stick out before",[eq(57),w(1.2)],d,80)
if part=="c2":
    for d in (.25,.3,.4): case("STICK","own key, empty hands before",[AWAY,w(1.2)],d,57)
    for d in (.25,.3,.4): case("STICK","own key, axe out before",[eq(80),w(1.2)],d,57)
if part=="d":
    a=cap("AXE")[0]
    q.bridge(["restart "+a,w(2.5),"call %s Create.OpenBook"%LP,w(2),"shot bag-book0",w(.3)]); spot("BOOK","s13-book")
    for i in range(2): case("BOOK","book open at the capture, restart %d"%(i+1),None,0,None)
    q.bridge(["shot bag-book1",w(.3),"restart "+a,w(2.5),"call %s Create.OpenBook"%LP,w(2),"call %s Create.CreateBuilding LeafShelter"%LP,"call %s Create.CloseTheBook false"%LP,w(1.5),"shot bag-bp0",w(.3)]); spot("BP","s13-bp")
    G=["get %s Create.CreateMode"%LP,"get %s Create._currentGhost"%LP]
    for i in range(2): case("BP","mid-blueprint, restart %d"%(i+1),None,0,None); say("      build mode, ghost: "+" ".join(re.findall(r"= .*",q.bridge(G))))
    q.bridge(["shot bag-bp1",w(.3)])
say("part %s: %d off"%(part,bad))
