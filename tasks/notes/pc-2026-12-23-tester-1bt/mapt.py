from s9 import *
I="static:TheForest.Utils.LocalPlayer Inventory."; tag="mapx"; EM="call %sStashLeftHand"%I; ER="call %sStashEquipedWeapon false"%I
if "run" in sys.argv:
    say(["select "+S,"restart "+S,"waitidle 20",EM,ER,"wait 1.5","capture t47map","waitidle 20"])
    r=Script(tag,S); r.do("call %sEquip 169 false"%I); r.shot("map out",2.6); r.do("axis Vertical 1 1","wait 1.2"); r.shot("map, walked",.3); r.do(EM); r.shot("map away",2.2); r.go(w=90)
j=json.load(open("../out/%s.json"%tag)); T=j["T"]; V=[("empty",[]),("own map",["call %sEquip 169 false"%I,"wait 2.5"]),("own compass",["call %sEquip 173 false"%I,"wait 2.5"]),("axe+lighter",["call %sEquip 80 false"%I,"call %sEquip 48 false"%I,"wait 2.5"])]
o=Image.new("RGB",(480*4,270*5)); pos=os.path.getsize(quick.LOG)
for k,(t,n) in enumerate(T): o.paste(Image.open(BR+"\\%s_l%d.png"%(tag,k)).convert("RGB").resize((480,270)),(480*(k+1),0))
for i,(n,ex) in enumerate(V):
    q(["select "+S,"restore t47map","waitidle 20","wait .5"]+ex+["shot mo%d"%i,"wait .1"],60); print(n,ask("~Rep Watch %s %s"%(j["f"].replace("\\","/"),S))[:80]); time.sleep(1.2)
    q(sum([["~Rep At %.3f FirstPerson 1"%t,"wait .5","shot mw%d_%d"%(i,k),"wait .1"] for k,(t,_) in enumerate(T)],[]),60); say(["~Rep Stop","wait 1.2"])
    for k,f in enumerate(["mo%d"%i]+["mw%d_%d"%(i,k) for k in range(len(T))]): im=Image.open(BR+"\\%s.png"%f).convert("RGB").resize((480,270)); ImageDraw.Draw(im).text((6,250),("WATCHER " if not k else "REPLAY ")+n,fill="yellow"); o.paste(im,(480*k,270*(i+1)))
o.save("../out/mapx.jpg",quality=88); log(pos,r"xception|\[Error|Arms replica|Held",w=700)
