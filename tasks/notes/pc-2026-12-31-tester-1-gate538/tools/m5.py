def hp_(h):
    a=re.search(r"= (-?[\d.]+)",rd("get %s EnemyHealth.Health"%h)[0]); return float(a.group(1)) if a else 99
def quick(tag,leave_at):
    look(15); r.cheats(GodMode=True,NoEnemies=False); had=set(roots()); h,_=male(6); m=r.mark(); pretype(W)
    g.run("set %s EnemyHealth.douseMult 2"%h,"set %s EnemyHealth.Health 5"%h,"call %s EnemyHealth.Burn"%h); end=time.time()+15
    while hp_(h)>0 and time.time()<end: time.sleep(.05)
    t0=time.time(); at=pos(h); face=(at[0]+3.2,at[1]+3.4,at[2]); B="set player Transform.position %.2f,%.2f,%.2f"
    q=g.run("tp %.2f %.2f %.2f 270"%(at[0]+3,P1[1],at[2]),*s.tilt(35),"wait 0.35","shot t132-%s-live"%tag,"call %s %s.Enter false"%(e2e.PLUGIN,LINE),errors_ok=True); t1=time.time()
    r.until("replay on",lambda:x.on(r),20); t2=time.time(); v=x.get(r,"_camView"); 
    for i in range(5):
        g.run(CAM%(face+(45,270)),"wait 0.12","shot t132-%s-%d"%(tag,i)); show("shot",i,"%.1f after the fall"%(time.time()-t0),"T",x.get(r,"_clock.T"),"body",bodyat(had),"old one there",rd("get %s GameObject.activeInHierarchy"%h)[0][-20:]); time.sleep(.2 if i<3 else 1)
    show(tag,"WATCH asked %.1f, on %.1f s after the fall"%(t1-t0,t2-t0),"view",v,"at",at)
    while time.time()-t2<leave_at: time.sleep(.05)
    x.leave(r); show("left %.1f s into it"%(time.time()-t2)); r.cheats(NoEnemies=True); 
    r.until("its body",lambda:dumm(had),12); b=bodyat(had); view_from(b[0][1]); g.run("shot t132-%s-after"%tag,"wait 0.3"); show("body after",b,"LOG",*["\n  "+l for l in seen(m)])
import shutil,os
quick("q1",3)
