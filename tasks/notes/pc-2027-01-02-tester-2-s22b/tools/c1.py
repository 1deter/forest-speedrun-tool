# T-2296 5: cooked and burnt start states: look from 2.6 m, RESTART, look again; the cooked one eaten, RESTART
R33=r.shared("33_fires_food"); FA=R33.A; VV={}
def stat():
    h=re.search(r"#-?\d+","\n".join(g.run("type GameStats 5000 all")[0].lines)); h=h.group(0) if h else None
    return [S.value(v) if not v.error else "ERR" for v in g.run("get %s GameStats._stats._cookedFood"%h,"get %s GameStats._stats._burntFood"%h,errors_ok=True)]
def fast(k): g.run("set static:UnityEngine.Time timeScale %g"%k)
def eye_(n,back=2.6,pitch=40):
    q=BB.of(r,"Cook",*FA); at=q[0][1] if q else (FA[0],92.9,FA[1]); g.run("tp %.2f %.2f %.2f 270"%(at[0]+back,at[1]+.6,at[2]),*S.tilt(pitch),"wait 0.8"); r.shot(n); return at
def prep(want):
    def f(r):
        BB.must(r,"Fire",*FA); BB.light(r,*FA); R33.put_on(r,FA); fast(5)
        R33.turned(r,FA,"past raw",("Raw","Cooking") if want=="Cooked" else ("Raw","Cooking","Cooked"),120); fast(1); VV[want]=R33.foods(r,FA); g.run(R33.home(r),"wait 0.5"); return []
    return f
t0=time.time(); SC="e2e-s22-cooked"; R33.food_state(r,SC,prep("Cooked")); show("cooked at capture",VV,"stats",stat()); eye_("ck-take")
mk=r.mark(); R33.again(r,SC); show("RESTART",R33.foods(r,FA)); eye_("ck-re")
ful=lambda:[S.value(v) for v in g.run("get player PlayerStats.Fullness","get player PlayerStats.Health","get player PlayerStats.Energy")]
g.run("set player PlayerStats.Fullness 0.4"); eye_("ck-eat",1.3,45); a=ful(); g.run("press Take 0.3","wait 2",errors_ok=True); r.shot("ck-eaten"); show("eat",a,ful(),"left on the fire",R33.foods(r,FA),"stats",stat())
R33.again(r,SC); show("RESTART after eating",R33.foods(r,FA),"fullness",ful()[0],"stats",stat()); eye_("ck-re2")
show([l[-150:] for l in r.said(mk).splitlines() if "FoodKeeper" in l],errs(mk)[:3],"s",round(time.time()-t0))
pr=[]
for n in ("ck-take","ck-re","ck-eat","ck-eaten","ck-re2"): small(n,n,(int(W_*.3),int(H_*.3),int(W_*.7),int(H_*.75)),560); Image.open("C:/ForestCopies/s22-%s.jpg"%n).save(r.folder/("s-"+n+".jpg")); pr.append("s-"+n)
sheet("food1",pr,3); Image.open(r.folder/"food1.jpg").save("C:/ForestCopies/s22-food1.jpg")
