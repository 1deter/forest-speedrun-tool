"""PR 107 step 2 beyond juggle.py: presses during the restore, empty hands, counts, stats."""
import sys,re,os,time; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import quick as q
SP="s-ccc913b05e0d"; LP="static:TheForest.Utils.LocalPlayer"; P="BepInEx_Manager OverlayPlugin._host._modules"
def go(s): return "call %s[practice].BridgeRestart %s"%(P,s)
def eq(i): return "call %s Inventory.Equip %d false"%(LP,i)
def w(s): return "wait %.2f"%s
def poll(n):
    o=[]
    for _ in range(n): o+=[q.RT,q.HELD,w(0.08)]
    return o
def hands(t):
    rows=[];ids=None;tm=None;t0=None
    for cmd,ls in q.blocks("> x\n"+t):
        if "realtimeSince" in cmd: tm=q.num(ls); t0=t0 or tm
        elif "HeldIds" in cmd:
            ids=",".join(m.group(1) for l in ls for m in [re.search(r"\[\d+\] (\d+)",l)] if m and m.group(1) not in("199","299")) or "-"
            if not rows or rows[-1][1]!=ids: rows.append((round(tm-t0,2),ids))
    return " | ".join("+%.2f %s"%r for r in rows)
COUNTS=["call %s Inventory.AmountOf %d false"%(LP,i) for i in (80,48,57)]
STATS=["get %s Stats.%s"%(LP,k) for k in ("Health","Armor","ColdArmor","Stamina")]
def counts(): return " ".join("%s"%q.num([l]) for l in q.bridge(COUNTS+STATS).splitlines() if "returned" in l or re.match(r"Stats\.",l))
def case(name,cmds,n=35):
    pos=os.path.getsize(q.LOG); t=q.bridge(cmds+["echo POLL"]+poll(n),150); log=q.log_since(pos)
    s="%s\n   hands: %s\n   counts axe lighter stick | health armor coldarmor stamina: %s\n"%(name,hands(t.split("\nPOLL",1)[1]),counts())
    s+="".join("   log: %s\n"%m[:300] for m in re.findall(r"(held at capture:[^\n]*|[^\n]{0,20}Inventory full[^\n]*|[^\n]*partly found[^\n]*|[^\n]*not all of its extras[^\n]*|[^\n]*Exception[^\n]*|hands put away[^|\n]*|the (?:right|left) hand[^,|]*|both hands[^,|]*)",log))
    print(s); out.write(s); out.flush()
def main():
    q.bridge(["restart "+SP,w(3)]); case("clean restart",["restart "+SP,w(3)],10)
    for i in range(3): case("stick out, axe pressed %.2f s into the restore #%d"%((.1,.3,.45)[i],i+1),["restart "+SP,w(3),eq(57),w(2),go(SP),w((.1,.3,.45)[i]),eq(80)])
    for d in (.1,.3,.45): case("axe+lighter out, stick pressed %.2f s into the restore"%d,["restart "+SP,w(3),go(SP),w(d),eq(57)])
    for i in range(3): case("axe put away before restart #%d"%(i+1),["restart "+SP,w(3),"call %s Inventory.StashEquipedWeapon false"%LP,w(1.5),"restart "+SP])
    e0=q.bridge(["get static:ForestOverlay.Game.LoadStep Ended"]); 
    for i in range(3): case("twice 0.8 s apart #%d"%(i+1),["restart "+SP,w(0.8),"restart "+SP])
    s="LoadStep.Ended %s -> %s\n"%(re.search(r"Ended = \d+",e0).group(0),re.search(r"Ended = \d+",q.bridge(["get static:ForestOverlay.Game.LoadStep Ended"])).group(0)); print(s); out.write(s)
if __name__=="__main__":
    out=open(sys.argv[1],"a",encoding="utf-8"); main()
