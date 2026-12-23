"""zw.py <spot> <first input ;-sep>: animator changes from 0.3 s before the input on, and the axe's place in the camera per frame"""
import b,sys,re
V="get static:TheForest.Utils.LocalPlayer Inventory.RightHand._held.transform."
L=["restart "+sys.argv[1],"waitidle 20","wait 3","anim watch 3","wait .3"]+sys.argv[2].split(";")
for _ in range(40): L+=[V+"localPosition","get static:TheForest.Utils.LocalPlayer FpCharacter.Grounded","get player Transform.position","get player Rigidbody.velocity"]
L+=["wait 1.5","log 60 nim"]
last={}
for c,r in b.run("\n".join(L),40):
    t=" / ".join(x for x in r if "__done" not in x)
    if c.startswith("get"):
        k=c.split(".")[-1]
        if last.get(k)!=t and k!="position": print(k,t[-75:])
        last[k]=t
    elif not c.startswith(("wait","restart")): print(c,"=>",t[:3000])
