import json; c1,l1=json.loads((r.folder/"bushes.json").read_text()); q=S.known(r,BSID)["bush"][0]
g.run("set static:Cheats NoEnemies true","call static:TheForest.Utils.Scene MutantControler.removeAllEnemies",errors_ok=True)
c=own("own-loaded"); g.run("wait 1"); l2=sorted((round(a[0],1),round(a[1],1),round(a[2],1)) for h,a in S.nearest(r,"BushDamage",40)); l1=[tuple(v) for v in l1]
show("after the load: own",c,"of",c1,"bushes",len(l2),"of",len(l1),"missing",[v for v in l1 if v not in l2][:6],"new",[v for v in l2 if v not in l1][:6])
