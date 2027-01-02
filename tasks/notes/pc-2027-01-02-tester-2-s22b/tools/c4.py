# T-2296 9: a rack: raw at the capture, done after the game's own clock ran on (ten times as fast), RESTART
t0=time.time(); FB=R33.B; SR="e2e-s22-rack"; RK={}
def hang(r):
    BB.must(r,"DryingRackLite",*FB); R33.put_on(r,FB,"DryingRack"); g.run("wait 2"); RK["raw"]=R33.foods(r,FB); g.run(R33.home(r),"wait 0.5"); return []
R33.food_state(r,SR,hang); q=BB.of(r,"Cook",*FB); show("raw at the capture",RK,"place",q)
def rk(n): 
    q=BB.of(r,"Cook",*FB); at=q[0][1] if q else (FB[0],94,FB[1]); g.run("tp %.2f %.2f %.2f 270"%(at[0]+2.4,at[1]-.3,at[2]),*S.tilt(0),"wait 0.8"); r.shot(n)
rk("rk-raw"); show([l[:110] for l in g.run("fields %s Cook"%q[0][0])[0].lines if re.search("time|Time|dry|Dry|cook|Status",l)][:16]); fast(10); rows=[]
while time.time()-t0<100:
    f_=R33.foods(r,FB); rows.append(f_); 
    if f_ and f_[0][1] not in (RK["raw"][0][1],"Cooking"): break
    g.run("wait 20")
fast(1); show("states on the way",rows[::max(1,len(rows)//6)],rows[-1]); rk("rk-done"); show("s",round(time.time()-t0))
