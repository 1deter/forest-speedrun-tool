# T-2297 6, its last half: a run that begins in Cave 2, entered on foot, no death yet; it holds the first death, he wakes in Cave 2, walks out
t00=time.time(); R4=P.load_file(e2e.ROOT/"tests"/"rounds"/"40_caves_lab.py","r40h"); r.cheats(GodMode=True,NoEnemies=True); g.run("release all","tab close")
if g.get(LP,"IsInCaves")!="True": g.run("tp -179.53 62 1019.43 217.8","wait 4","axis Vertical 1 2.5","wait 2.7","press Take","wait 0.6"); w14.through(r)
r.set("deaths","_choiceCfg.Value","GameDeath"); at_=R4.here(r); show("begins at",at_,g.get(LP,"IsInCaves"))
SC="e2e-s31-cave2%s"%time.strftime("%M%S")
def killed2(r_,out):
    """R4.killed asks only for a place in a cave, which is true at once here: wait until he lies and until he stands again"""
    r.cheats(GodMode=False,NoEnemies=True); g.run(R4.KILL); on=lambda: g.get(LP,"FpCharacter.enabled")
    r.until("he is taken",lambda: on()=="False",15); r.until("he wakes",lambda: on()=="True" and g.get(LP,"IsInCaves")=="True",50); r.cheats(GodMode=True,NoEnemies=True); g.run("wait 2"); out["wake"]=me()
SC=SC; clock.make_state(r,SC,at_,hands=True,narrow=True); mk0=r.mark()
OC=S.film(r,SC,[(1.5,None,"begins"),(3,killed2,"woken"),(0,R4.walk_out_of_2,None),(0,("wait 1",),"surface")],state={"hands":True},at=at_)
show("woke at",OC.get("wake")); show("film",round(time.time()-t00,1),{k:round(v["t"],2) for k,v in OC["at"].items()},[l[21:220] for l in r.said(mk0).splitlines() if "Bridge" not in l and re.search(r"cave|captur|death",l,re.I)][:10])
fl=sorted((e2e.CONFIG/"segments").rglob("*%s*"%SC),key=lambda p:p.stat().st_mtime) if (e2e.CONFIG/"segments").exists() else []; fs=x.files(r).runs(SC); show("files",[str(q)[-60:] for q in fs][:2])
try: show("track",[l for l in open(fs[-1],encoding="utf-8",errors="replace").read().splitlines() if l.startswith("e|")][:8])
except Exception as e: show("track not read",str(e)[:100])
