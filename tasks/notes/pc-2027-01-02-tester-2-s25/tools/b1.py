# T-2888 1, 2: a raw piece at 5 s, start state; dried at ten times; RESTART; 3 s on; dried again, RESTART; RESTART while raw
W_,H_=1920,1080; R33=r.shared("33_fires_food"); FB=R33.B; SR="e2e-s25-rackb"; RK={}; t0=time.time(); mk=r.mark()
def fast(k): g.run("set static:UnityEngine.Time timeScale %g"%k)
def rs(t):
    o=[]
    for h_,at in BB.of(r,"Cook",*FB): q=g.run("get %s Transform.position"%h_,"get %s Transform.eulerAngles"%h_,"get %s Transform.parent"%h_,errors_ok=True); o.append((h_,[round(v,3) for v in nums(q[0])],[round(v,1) for v in nums(q[1])],(q[2].lines or ["?"])[0][-75:]))
    show(t,R33.foods(r,FB),o); return o
def rk(n):
    q=BB.of(r,"Cook",*FB); at=q[0][1] if q else (FB[0],94,FB[1]); g.run("tp %.2f %.2f %.2f 270"%(at[0]+2.4,at[1]-.3,at[2]),*S.tilt(0),"wait 0.8"); r.shot(n)
def dry(sec=75):
    fast(10); z=time.time()
    while time.time()-z<sec:
        g.run("wait 20"); f_=R33.foods(r,FB)
        if not f_ or all(v[1]!="Cooking" for v in f_): break
    fast(1)
def hang(r):
    BB.must(r,"DryingRackLite",*FB); R33.put_on(r,FB,"DryingRack"); g.run("wait 2"); RK["raw"]=R33.foods(r,FB); g.run(R33.home(r),"wait 0.5"); return []
def keeper(m,n=6): show([l[-200:] for l in r.said(m).splitlines() if "FoodKeeper" in l][-n:],errs(m)[:4])
show("enemies before",len(S.nearest(r,"EnemyHealth",80))); R33.food_state(r,SR,hang); rs("at the capture"); rk("rk-raw")
import glob,os
fs=[f for f in glob.glob("C:/ForestCopies/2/BepInEx/config/ForestOverlay/**/*%s*"%SR,recursive=True) if os.path.isfile(f)]; show([os.path.basename(f) for f in fs][:6])
for f in fs:
    d_=open(f,"rb").read(); import gzip
    d_=(gzip.decompress(d_) if d_[:2]==b"\x1f\x8b" else d_).decode("utf-8","replace"); show([l[:200] for l in d_.splitlines() if l.startswith("food")][:4])
b_=R33.again(r,SR); rs("armed"); dry(); rs("dried"); show("enemies near",len(S.nearest(r,"EnemyHealth",80))); rk("rk-done"); R33.again(r,SR); rs("RESTART 1"); rk("rk-re1"); g.run("wait 3"); rs("3 s on"); keeper(mk); show("s",round(time.time()-t0))
