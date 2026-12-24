from s3r import *
def e(n): return own(state(n)).get("effigy 572,952")
t0=time.time(); tag=[a for a in A0 if a!="x"][0]; ID="zzx"+tag
R("restart zzs","waitidle 30","wait 1","tab close",timeout=60); p=pos()
print(z(H+"Light %s %s"%(EX,EZ),"wait 3",show=False)[0],e("e1")); R("tp 577 %.1f 958 180"%(gy(577,958)+2.4),"wait .5","shot eA%s"%tag,"tp %.2f %.2f %.2f 284"%p,"wait .5")
spot(ID,"%.2f %.2f %.2f 284 0"%p,"%.2f %.2f %.2f 3 60 3"%p,"633.6 92 -681.4 .5 60 6"); capstart(ID); print("after capture",e("e2"))
m=mark(); R("restart "+ID,"waitidle 30","wait 1.5","tab close",timeout=60); print("after RESTART",e("e3")); print(z(H+"Flames %s/e.fl 572.2 951.6 5"%O,show=False),open(O+"/e.fl").read()[:300])
R("tp 577 %.1f 958 180"%(gy(577,958)+2.4),"wait 1","shot eB%s"%tag); shot("eA"+tag,"eB"+tag); sheet(["eA"+tag,"eB"+tag],"eff%s.jpg"%tag,800,2); since(m,"xception|fire:|ffigy|in place: done"); print("s",round(time.time()-t0))
