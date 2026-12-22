import sys,re,os,time,quick as q; from mk import mk; import g
C=(836.0,12.0,868.0); out=open("../notes/pr107-coins-88a778ee.txt","a",encoding="utf-8")
def say(s): print(s,flush=True); out.write(s+"\n"); out.flush()
T="type PickUp 60 max=200"
def near(t):
    r=[]
    for h,n,p in re.findall(r"(#-?\d+)  (Pooling/Pool_Greebles/(?:Cash|Coins)\S+)  \(([^)]*)\)[^\n\[]*m(?=\n|\r)",t):
        x=[float(v) for v in p.split(",")]
        if sum((a-b)**2 for a,b in zip(x,C))<3**2: r.append((h,n.split("/")[2],p))
    return r
BAG=["call static:TheForest.Utils.LocalPlayer Inventory.AmountOf %d false"%i for i in (38,91)]
def bag(): return [int(q.num([l])) for l in q.bridge(BAG).splitlines() if "returned" in l]
p=sys.argv[1]
if p=="cap":
    n=near(q.bridge([T])); say("pile before: %d, cash coins in the bag %s"%(len(n),bag()))
    q.bridge(["call %s PickUp.Collect"%h for h,_,_ in n]+["wait 1.5"]); say("after taking: %d, bag %s"%(len(near(q.bridge([T]))),bag()))
    i=mk("t1-coins",[],None); open("COIN","w").write(i); say("spot "+i+", 2 s on the pile has %d"%len(near(q.bridge(["wait 2",T]))))
if p=="run":
    s=open("COIN").read(); say("== new launch, Slot 1 loaded"); pos=os.path.getsize(q.LOG)
    q.bridge(["set %s SpikeMs 10"%q.FT,q.SPK])
    t=q.bridge(["restart "+s,q.FR,"hold Run 9","axis Vertical 1 3","wait 2",T,q.FR,"wait 1","axis Vertical -1 3","wait 3","axis Vertical 1 3","wait 3","wait 1",q.FR,q.SPK,T,"shot coin-run"]); time.sleep(1)
    parts=t.split("> #"); ty=[x for x in parts if "type PickUp" in x]
    say("pile 2 s on: %d, 10 s on: %d; frames %s; bag %s"%(len(near(ty[0])),len(near(ty[1])),re.findall(r"frameCount = (\d+)",t),bag()))
    for l in q.log_since(pos).splitlines():
        if "Spikes:" in l: say(l[:1800])
        elif re.search(r"in place: done|after restoring|[Ll]ate|Exception",l): say(l[:1500])
if p in("poll","quick"):
    s=open("COIN").read(); say("== new launch, Slot 1 loaded, polled"); c=(["restart s-1dbcd6fe2e68","wait 4","tp 838 13 866","wait 3",T] if p=="quick" else [])+["echo GO","restart "+s]
    for _ in range(14): c+=[q.RT,T,"wait 0.15"]
    t=q.bridge(c); b=q.blocks("> x\n"+t.split("\nGO",1)[1]) if p!="x" else []; say("before: %d"%len(near(t.split("echo GO")[0]))); t0=None;r=[]
    for cmd,ls in b:
        if "realtime" in cmd: tm=q.num(ls); t0=t0 or tm
        if "type PickUp" in cmd: r.append("+%.2f:%d"%(tm-t0,len(near("\n".join(ls)+"\n"))))
    say(" ".join(r)); q.bridge(["shot coin-poll"])
