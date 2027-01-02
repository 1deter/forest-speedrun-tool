# the rack again: raw start, sped to done, RESTART: id, age, state, look; what the log says
t0=time.time(); mk=r.mark(); R33.again(r,SR)
def rs(t): 
    q=BB.of(r,"Cook",*FB); show(t,R33.foods(r,FB),q,[S.value(v) if not v.error else v.error[:50] for v in (g.run("get %s Cook._startTime"%q[0][0],"get %s Cook._doneTime"%q[0][0],"get %s Cook._cookDuration"%q[0][0],"get static:UnityEngine.Time time") if q else [])])
rs("first"); rk("rk-re"); g.run("wait 5"); rs("5 s on")
show([l[-170:] for l in r.said(mk).splitlines() if re.search("FoodKeeper|ood",l)][:8],errs(mk)[:3],"s",round(time.time()-t0)); pr=[]
for n in ("rk-raw","rk-done","rk-re"): small(n,n,(int(W_*.3),int(H_*.3),int(W_*.7),int(H_*.75)),420); Image.open("C:/ForestCopies/s22-%s.jpg"%n).save(r.folder/("s-"+n+".jpg")); pr.append("s-"+n)
sheet("rack",pr,3); Image.open(r.folder/"rack.jpg").save("C:/ForestCopies/s22-rack.jpg")
