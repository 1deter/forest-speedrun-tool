"""bagw.py <tag>: WATCH that run at the recorded shot times in first person; the watcher's own bag before / during / after; pairs in out/<tag>-pairs*.jpg"""
import b,sys,json,re,os,quick
from PIL import Image,ImageDraw
tag=sys.argv[1]; j=json.load(open("../out/%s.json"%tag)); n=open("../out/n.txt").read().strip(); P="call static:RD"+n; S="s-28a000000008"; f=j["f"].replace("\\","/")
pos=os.path.getsize(quick.LOG)
L=["set static:TheForestAtmosphere Instance.TimeOfDay 30","select "+S,"restart "+S,"waitidle 20","wait 1.5",P+"Bag Save",P+"Rep Watch %s %s"%(f,S),"wait 1.2"]
for k,(t,_,_) in j["T"].items(): L+=[P+"Rep At %.3f FirstPerson 100"%t,"wait .35","shot x"+k,"wait .1"]
L+=[P+"Rep At %.3f FirstPerson 100"%j["T"][tag+"_9"][0],"wait .4",P+"Bag Cams C:/ForestCopies/x3/out/seen.txt replay-bag-up"]
for k in (1,2): L+=[P+"Rep At %.3f FirstPerson 100"%j["T"][tag+"_%d"%k][0],"wait .4",P+"Card Read C:/ForestCopies/x3/out/card.txt replay_%d"%k]
L+=[P+"Rep At %.3f FirstPerson 100"%j["T"][tag+"_1"][0],"wait .3",P+"Bag Diff",P+"Rep Stop","wait 1.2",P+"Bag Diff","get static:UnityEngine.Time timeScale","shot xend","wait .2","call static:TheForest.Utils.LocalPlayer Inventory.ToggleInventory","wait 1.2",P+"Bag Cur 57 false 0","wait .5",P+"Bag Hov","shot xown","wait .3","call static:TheForest.Utils.LocalPlayer Inventory.ToggleInventory","wait 1.2",P+"Bag Diff"]
for c,r in b.run("\n".join(L),80):
    x="\n".join(y for y in r if not y.startswith("ok (") and "__done" not in y)
    if "Rep At" not in c and c.startswith(("call","get")) or "rror" in x: print(c[-50:],"|",x.split("returned ")[-1][:1500])
B=r"C:\ForestCopies\3\BepInEx\config\ForestOverlay\bridge"
T=list(j["T"].items())
for part in range(0,len(T),6):
    q=T[part:part+6]; o=Image.new("RGB",(1920,540*len(q)))
    for i,(k,v) in enumerate(q):
        for s,nm in enumerate((k,"x"+k)):
            im=Image.open(B+"\\"+nm+".png").convert("RGB").resize((960,540)); d=ImageDraw.Draw(im); d.text((10,515),("run " if s==0 else "replay ")+"%.2f %s"%(v[0],v[1]),fill="yellow"); o.paste(im,(960*s,540*i))
    o.save("../out/%s-pairs%d.jpg"%(tag,part//6),quality=85)
for l in open(quick.LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines():
    if re.search(r"xception|\[Error|\[Warn|Replay |NullRef",l) and "Bridge:" not in l: print("LOG",l[:500])
