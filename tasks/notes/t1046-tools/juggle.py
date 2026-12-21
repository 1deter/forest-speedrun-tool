import sys,re,os; sys.path.insert(0,os.path.dirname(os.path.abspath(sys.argv[0])))
import quick as q
SP="s-5e4fa6c2f1ee"; LP="static:TheForest.Utils.LocalPlayer"
R="restart "+SP
def eq(i): return "call %s Inventory.Equip %d false"%(LP,i)
AWAY="call %s Inventory.StashEquipedWeapon false"%LP
SW="call %s ScriptSetup.pmControl.SendEvent stickAttack"%LP
def w(s): return "wait %.2f"%s
def poll(n): 
    o=[]
    for _ in range(n): o+=[q.RT,q.HELD,"get %s ScriptSetup.pmControl.ActiveStateName"%LP,w(0.08)]
    return o
CASES={
 "stick,restart":[eq(57),w(2),R],
 "stick,restart x2 1.0s":[eq(57),w(2),R,w(1.0),R],
 "stick,restart x2 1.5s":[eq(57),w(2),R,w(1.5),R],
 "stick,restart x2 0.3s":[eq(57),w(2),R,w(0.3),R],
 "restart, stick at 0.3s":[R,w(0.3),eq(57)],
 "stick, restart, stick at 0.3s":[eq(57),w(2),R,w(0.3),eq(57)],
 "stick, restart, stick at 1.1s":[eq(57),w(2),R,w(1.1),eq(57)],
 "mid swing":[SW,w(0.15),R],
 "mid equip stick":[eq(57),w(0.1),R],
 "stick x4 0.4s":[eq(57),w(2),R,w(0.4),R,w(0.4),R,w(0.4),R],
 "book open 1.5s":["call %s Create.OpenBook"%LP,w(1.5),R],
 "book open 0.2s":["call %s Create.OpenBook"%LP,w(0.2),R],
 "book open, x2 1.0s":["call %s Create.OpenBook"%LP,w(1.5),R,w(1.0),R],
 "stick, book open":[eq(57),w(1.5),"call %s Create.OpenBook"%LP,w(1.5),R],
}
sel=sys.argv[2:] or list(CASES)
out=open(sys.argv[1],"a",encoding="utf-8")
for k in sel:
    pos=os.path.getsize(q.LOG)
    t=q.bridge([R,w(3)]+CASES[k]+["echo POLL"]+poll(35),150)
    log=q.log_since(pos)
    tail=t.split("\nPOLL",1)[1]
    pre=t.split("\nPOLL",1)[0]
    rows=[];ids=None;tm=None;t0=None
    for cmd,ls in q.blocks("> x\n"+tail):
        if "realtimeSince" in cmd: tm=q.num(ls); t0=t0 or tm
        elif "HeldIds" in cmd: ids=[m.group(1) for l in ls for m in [re.search(r"\[\d+\] (\d+)",l)] if m and m.group(1) not in("199","299")]
        elif "ActiveState" in cmd:
            m=re.search(r'"(.*)"',"".join(ls)); r=(",".join(ids) or "-", m and m.group(1))
            if not rows or rows[-1][1]!=r: rows.append((round(tm-t0,2),r))
    s="\n## %s\n%s\n"%(k," | ".join("+%.2f %s [%s]"%(a,b[0],b[1]) for a,b in rows))
    s+="".join("  restart: %s\n"%m for m in re.findall(r"restart \S+ .*done in ([\d.]+ s)",log))
    s+="".join("  err: %s\n"%l for l in pre.splitlines() if "error" in l)
    s+="".join("  log: %s\n"%m.strip(" ,|") for m in re.findall(r"(hands [^,|]*|[^|\n]{0,60}re-equip[^|,\n]*)",log)[-6:])
    print(s); out.write(s); out.flush()
