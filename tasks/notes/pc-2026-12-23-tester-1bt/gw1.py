from gr0 import *
j=json.load(open("../out/gate.json")); T=j["T"]; H=gs(); pos=os.path.getsize(quick.LOG)
C="call static:TheForest.Utils.LocalPlayer Inventory."
q(["select "+S,"restart "+S,"waitidle 20","wait .5"]); H=gs(); print("before",[re.search(r"\([^)]*\)",val(q([A1%h])))[0] for h in H]); print(ask("~Rep Watch %s %s"%(j["f"].replace("\\","/"),S))[:60]); time.sleep(1.2)
q(sum([["~Rep At %.3f FirstPerson 1"%t,"wait .35","shot gw%d"%k,"wait .06"] for k,(t,_) in enumerate(T)],[]),60)
q(["~Rep At 0.5 FirstPerson 1","wait .2"]); L=["~Rep Go"]
for i in range(38): L+=["wait .5","~Rep State"]+[A1%h for h in H]
t=None; row={}
for c,r in q(L,60):
    x=" ".join(r)
    if "Rep State" in c: t=re.search(r" t ([\d.]+)",x)[1]; print("\n"+t if False else " |"+t,end="")
    elif "_target1" in c: print(" "+re.search(r"\(0, ([\d.]+)",x)[1] if re.search(r"\(0, ([\d.]+)",x) else " ?",end="")
print(); say(["~Rep Stop","wait 1.2"]); print("after ESC",[re.search(r"\([^)]*\)",val(q([A1%h])))[0] for h in H])
n=len(T); o=Image.new("RGB",(n*320,360))
for k in range(n):
    for c,p in enumerate(("gate_l%d"%k,"gw%d"%k)):
        im=Image.open(BR+"\\%s.png"%p).convert("RGB").resize((320,180)); ImageDraw.Draw(im).text((5,165),("RUN " if c==0 else "REPLAY ")+"%.1f %s"%tuple(T[k]),fill="yellow"); o.paste(im,(k*320,c*180))
x=Image.new("RGB",(5*384,216*4)); o=o.resize((n*384,432))
x.paste(o.crop((0,0,5*384,432)),(0,0)); x.paste(o.crop((5*384,0,n*384,432)),(0,432)); x.save("../out/gate.jpg",quality=88); log(pos,r"xception|\[Error|Replay (world|parts)",w=300)
