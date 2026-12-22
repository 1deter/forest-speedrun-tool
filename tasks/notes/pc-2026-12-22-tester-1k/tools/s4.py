from wt import *
import k1,mk
z.PRE="v"; cells=lambda: (lambda c:c[:c.index("unused:")])(k1.cells())
for hold in(None,"0F"):
    watch(hold=.5); hold and dn(hold); seen=set()
    for _ in range(18): seen.update(cells()); time.sleep(.2)
    hold and up(hold); key(ESC); time.sleep(1.5); print("live",hold,"lit:",sorted(seen))
i=mk.mk("axe-hard",["tp 428 78.48 -4","wait 2","call %s Inventory.Equip 80 false"%LP,"wait 2.5"],None); print("spot",i)
H=q.HELD
print(R(["restart "+i,"wait 1.5",H])[-250:])
for w in(.3,.8,1.2):
    p=pos(); R(["set static:Cheats GodMode true","tp 428 100 -4"]); 
    for _ in range(80):
        if G("%s FpCharacter.Grounded"%LP)=="True" and xyz()[1]<82: break
        time.sleep(.05)
    time.sleep(w-.1 if w>.3 else .2); t=R(["anim"]); st("landing %.1f"%w); r=R(["restart "+i,"wait .5",H,"anim"]); st("restarted"); print(re.findall(r"returned.*",r)); print(log(p,"landing|tagger|nockback|xception|Restart|held|Held")); a=xyz(); dn("11"); time.sleep(.5); up("11"); print("walk",a,xyz())
print("anim after:",r[-900:]); sheet(4)
