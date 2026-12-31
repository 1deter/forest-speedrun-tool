fresh(); x.calm(r); A=s.known(r,"e2e-tap-e")["at"]
g.run("tp %.2f %.2f %.2f 270"%(SP[0]+8,53,SP[2]),"wait 2",*s.tilt(15)); g.run("wait 2"); refind()
def snapall(): return {c[0]:(c[1][-20:],solid(c[0]),c[3]) for c in cases()}
b4=snapall(); me=d.here(r); r.shot("12-before"); sp=[k for k,v in b4.items() if "Spotty(Clone)001" in v[0]][0]; keep(sp=sp,b4=b4); show("he",me,sp,b4[sp])
m=s.show(r,"e2e-tap-e"); s.view(r,"FirstPerson"); g.run(*s.stand(r,A["shut"]["t"]-0.1)); g.run("wait 2.5"); r.shot("12-shut"); show("in the replay",solid(sp)); t0=time.time(); g.run(TOG); 
g.run("wait %.1f"%(A["one"]["t"]-A["shut"]["t"]-0.7)); r.shot("12-one"); show("T",vals("get %s._clock.T"%RU)); g.run("wait 5"); show("played s",round(time.time()-t0,1),st()["T"]); 
x.leave(r); g.run("wait 1"); a=snapall(); r.shot("12-after"); show("he",d.here(r),"on",x.on(r),a[sp])
for k in b4: show("  ",b4[k][0],"SAME" if a.get(k)==b4[k] else ("DIFFERS",b4[k],a.get(k)))
show(shoved(m),errs(m))
