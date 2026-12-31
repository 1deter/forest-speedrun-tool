SID="e2e-r35-blood2"
def dmg(h): 
    q=g.run(*['call %s EnemyHealth.bloodPropertyBlock.GetFloat "_Damage%d"'%(h,i) for i in (1,2,3,4)],errors_ok=True)
    return [(a.error or " ".join(a.lines)).replace("returned","").strip()[:40] for a in q]
N=["b2-clean-1","b2-clean-2","b2-hit-1","b2-hit-2","b2-hit-3","b2-hit-4"]
def go(r,out):
    f35.awake(r); had=[e[0] for e in enemies(60,"mutant_male")]; new=[]
    for i in range(5):
        f35.call(r,"male",5); g.run("wait 1.5"); new=[e for e in enemies(60,"mutant_male") if e[0] not in had]
        if new: break
    if not new: return
    h=new[0][0]; out["who"]=new[0][2]; f35.angry(r)
    for n in N:
        if n=="b2-hit-1":
            out["before"]=dmg(h)
            for i in (0,1,2,3): g.run("call %s EnemyHealth.setSkinDamage %d"%(h,i),"call %s EnemyHealth.setSkinDamage %d"%(h,i),errors_ok=True)
            g.run("wait 0.2"); out["after"]=dmg(h)
        g.run(*face(h,2.3,12,1.1)); s.moment(r,out,n)
out=s.film(r,SID,[(1.5,go,None),(0,("wait 0.5",),"end")],state={"hands":True}); r.cheats(NoEnemies=True)
show({k:out.get(k) for k in ("who","before","after")},{k:round(v["t"],2) for k,v in out["at"].items()})
mark=s.show(r,SID)
s.beside(r,out,[n for n in N if n in out["at"]],"a male: clean, then bloody",crop=None)
s.over(r,mark)
