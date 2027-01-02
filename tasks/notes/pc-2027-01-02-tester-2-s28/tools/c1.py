# step 3, 4, 5: the chair
b.clean(r); e=b.put(r,"Chair",636,-709,back=6); show(e or "built")
B_=lambda: S.nearest(r,"activateBench",80)[0]
def st_(t):
    h_=B_()[0]; q=g.run("get %s activateBench.Sitting"%h_,"get %s activateBench.enabled"%h_,"get %s AnimControl.sitting"%LP,"get %s FpCharacter.enabled"%LP,errors_ok=True); show(t,me(),dict(zip(("chair.Sitting","chair.on","he sits","fpc"),[(v.error or S.value(v)).split()[0][:14] for v in q])))
def come(d=2.2):
    at=B_()[1]; g.run("tp %.2f %.2f %.2f 180"%(at[0],at[1]+.5,at[2]+6),"wait 0.8","tp %.2f %.2f %.2f 180"%(at[0],at[1]+.5,at[2]+d),*S.tilt(25),"wait 1.2")
g.run("tp 650 %.2f -700 270"%(LAND[1]+.2),"wait 1.2"); g.run("capture e2e-s28-chair",timeout=240); g.run("wait 1"); clock.make_state(r,"e2e-s28-chr",(655.0,LAND[1],-700.0),hands=True,start="manual")
for t,l in (("Quick load","restore e2e-s28-chair"),("RESTART","restart e2e-s28-chr"),("Go","go e2e-s28-go")):
    come(); T_(); st_(t+" | seated"); mk=r.mark(); g.run(l,"wait 1",timeout=300,errors_ok=True); st_("   after"); show("  ",errs(mk)[:3],tells(mk)); walk(); come(); T_(); st_("   back at it, E once"); r.shot("c-"+t.replace(" ","")); T_(); st_("   E again")
# by hand
come(); T_(); st_("4: E sits"); T_(); st_("4: E up"); T_(); st_("4: E on the spot"); come(); T_(); st_("4: away, back, E"); T_(); st_("4: up")
sheet("c",["c-Quickload","c-RESTART","c-Go"],3,".png"); i=Image.open(r.folder/"c.jpg"); i.resize((1200,int(i.height*1200/i.width))).save("C:/ForestCopies/s28-c.jpg")
