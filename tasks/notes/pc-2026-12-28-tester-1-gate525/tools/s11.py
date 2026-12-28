# steps 4b, 5: a loose stick on the surface, then with sticks full
exec(open("C:/ForestCopies/t93/s.py").read())
ID="57"; L=lambda r=6: sorted((h,n.split("/")[0]+"/"+n.split("/")[-1],p) for h,n,p in near("PickUp",r,skip=None) if "tick" in n)
run("call %s Inventory.RemoveItem 57 5 false false"%ME,"tp 428 78 -4 0","wait 4"); print("held",held()); base=vec("player Transform.position"); b=L(30); print("sticks near",len(b),b[:8])
done=None
for h,n,p in sorted([x for x in b if "High" in x[1]],key=lambda x:d(x[2],base))[:8]:
    s=(p[0]-.9,p[1]+1.6,p[2]); aim(p,s); a={x[2] for x in L()}; h0=held(); N="e2e-t93-W%s"%h[-4:]; print("capture",run("capture "+N,"wait 1")[0].error); shot("T0")
    m0=mark(); key(); c={x[2] for x in L()}
    if held()>h0: done=(p,s,N); break
    print("no E on",n,p)
p,s,N=done; print("stick",n,p,"held",h0,"->",held(),"gone",a-c,"new",c-a); shot("T1")
run("restore "+N,"wait 1.5"); aim(p,s); c={x[2] for x in L()}; print("quick load: held",held(),"same places",c==a,"missing",a-c,"extra",c-a,"at place",sum(d(x[2],p)<.3 for x in L())); shot("T2")
# full
run("call %s Inventory.AddItem 57 200 true false null"%ME,"wait 1"); full=held(); aim(p,s); F=N+"F"; run("capture "+F,"wait 1"); a={x[2] for x in L()}; shot("T3")
key(); time.sleep(1); c={x[2] for x in L()}; print("FULL held",full,"after E",held(),"gone",a-c,"new (the copy)",c-a); shot("T4")
run("restore "+F,"wait 1.5"); aim(p,s); c={x[2] for x in L()}; print("quick load: held",held(),"missing",a-c,"extra",c-a,"within 0.6 m",sum(d(x[2],p)<.6 for x in L())); shot("T5")
print("LOG",said(m0,"stay away, not in","put back that read","xception","[Error") or "none")
print("put back",re.findall(r"pickups put back \d+",LOG.read_bytes()[m0:].decode("utf-8","replace"))); sheet("T0","T1","T2","T3","T4","T5")
