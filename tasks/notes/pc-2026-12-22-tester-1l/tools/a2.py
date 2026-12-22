from z import *
RES(1920,1080); p=os.path.getsize(q.LOG)
print(R(["select zzt153","restart zzt153","wait 2"])[-300:]); S("a2-0",w=640)
assert G("%s FpCharacter.Grounded"%LP)
key("11",.15); time.sleep(.5)
print(R(["call %s Create.CreateBuilding Fire"%LP,"wait .6"])[-300:]); S("a2-1",w=640)
key(SC["e"]); time.sleep(1.2); S("a2-2",w=640)
R(["wait .3"]);t=R(["type TheForest.Buildings.Creation.Craft_Structure"]); h=re.search(r"(#-?\d+)  Ghost_Fire",t).group(1)
print(R(["call %s Craft_Structure.Build"%h,"wait .8"])[-250:]); S("a2-3",w=640)
dn("11"); time.sleep(2.2)
for i in range(12):
    time.sleep(.4)
    if log(p,"finish|Finish"): break
up("11"); print(i,P()); S("a2-4",w=640)
print("\n".join(x[:180] for x in log(p,"armed|Run|xception|uild|started")[-14:]))
