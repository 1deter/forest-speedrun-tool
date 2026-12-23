from rn1 import *
p=os.path.getsize(q.LOG)
R(["tp 640.2 95.3 -709.3 0","wait .8"]); dn("2F"); time.sleep(.3); SS("m0",0); up("2F"); time.sleep(.5)
key("0F"); time.sleep(1.6); SS("m1"); key("0F"); time.sleep(1.5); SS("m2")
R(["tp 642.6 95.3 -709 0","wait .9"]); SS("n0"); move(6,30,0); SS("n1"); move(6,60,0); SS("n2"); move(12,-45,0); SS("n3")
place("TrapDeadfall","630 95.3 -715 0",True); tr=objs("trapTrigger",60)[0][0]
R(["call %s trapTrigger.SprungTrap"%tr,"wait .8","call %s trapTrigger.enableTrapReset"%tr,"wait .3"])
pp=re.search(r"resetTrigger.transform.position = \((.*?)\)",R(["get %s trapTrigger.resetTrigger.transform.position"%tr])).group(1).split(","); x,y,z=map(float,pp); print("reset at",pp)
for k,d in enumerate((2.2,1.4,.7)): R(["tp %.2f 95.3 %.2f 0"%(x,z-d),"wait .8"]); (k==0 and move(4,0,40)); SS("t%d"%k)
json.dump(T,open("rn2.json","w")); print(T)
from lt import fin; fin("zzb1")
print("\n".join(l[:230] for l in log(p,"Replay cards|xception|finished|Replay (props|prompts)")))
