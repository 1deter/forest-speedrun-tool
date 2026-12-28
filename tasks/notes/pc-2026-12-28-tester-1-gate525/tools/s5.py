# step 1 and 2: capture A, real E, quick load, three times; bottle chosen by place
exec(open("C:/ForestCopies/t93/s.py").read())
S,near_to=((148.4,-119.3,-144.2),(148.83,-120.9,-142.37)) if "4" in sys.argv else ((151.8,-120.6,-146.6),(152.58,-122.23,-147.43))
N="e2e-t93-"+sys.argv[1]
aim(near_to,S); time.sleep(1); bs=B(20); print(bs)
h,n,p=min(bs,key=lambda x:d(x[2],near_to)); print("bottle",n,h,p,"off",round(d(p,near_to),2)); assert d(p,near_to)<.6
json.dump([p,S],open("C:/ForestCopies/t93/out/at.json","w"))
for f in ("_disableInsteadOfDestroy","_poolManagerDespawnCreature","_poolManagerPool","_infinite","_destroyTarget"): print("  ",run("get %s PickUp.%s"%(h,f))[0].lines)
if run("get %s Inventory.LeftHand._itemId"%ME)[0].error: run("press Lighter","wait 2.5")
aim(p,S); r=run("capture "+N,"wait 1")[0]; print("capture:",r.lines,r.error); m0=mark(); tell("capture",p,S,m0); shot("A0")
for i in (1,2,3):
    aim(p,S); m0=mark(); key(); tell("%d after E"%i,p,S,m0); shot("A%de"%i)
    m0=mark(); r=run("restore "+N,"wait 1.5")[0]; tell("%d quick load"%i,p,S,m0); shot("A%dq"%i)
    print("      put back:",re.findall(r"pickups put back \d+","\n".join(l for l in LOG.read_bytes()[m0:].decode("utf-8","replace").splitlines())))
sheet("A0","A1e","A1q","A2e","A2q","A3e","A3q")
