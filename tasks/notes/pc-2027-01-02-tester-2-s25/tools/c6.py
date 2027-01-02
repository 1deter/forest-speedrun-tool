# T-2889 3: a chair's own `Sitting` after a load; first the plain case without a load, then RESTART while sitting; Take
b.clean(r); e=b.put(r,"Chair",636,-709,back=6); show(e or "built")
B_=lambda: S.nearest(r,"activateBench",80)[0]
def st_(t):
    h_=B_()[0]; q=g.run("get %s activateBench.Sitting"%h_,"get %s activateBench.enabled"%h_,"get %s AnimControl.sitting"%LP,errors_ok=True); show(t,dict(zip(("bench says sitting","bench on","he sits"),[v.error or S.value(v).split()[0] for v in q]))); return q
def come():
    at=B_()[1]; g.run("tp %.2f %.2f %.2f 0"%(at[0],at[1]+.3,at[2]-5),*S.tilt(20),"wait 0.8","axis Vertical 1 0.35","wait 1.2")
def E_(): g.run("press Take","wait 2")
for n in (1,2): come(); st_("plain %d: came"%n); E_(); st_("E"); r.shot("pl%d"%n); E_(); st_("E again"); 
clock.make_state(r,"e2e-s25-chair2",(650.0,LAND[1],-700.0),hands=True,start="manual")
come(); E_(); st_("E: sits"); g.run("restart e2e-s25-chair2","wait 1",timeout=300); st_("RESTART"); 
for n in range(4): come() if n in (0,3) else 0; st_("came" if n in (0,3) else "stays"); E_(); st_("E no. %d"%(n+1))
fr_("end"); small("pl1")
