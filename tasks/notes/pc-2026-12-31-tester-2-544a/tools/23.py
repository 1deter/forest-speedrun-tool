end(); g.run("wait 1"); show("on",x.on(r),burns()); m=r.mark(); fuel(10); wc(); s.view(r,"FirstPerson"); g.run(TOG); 
n=0
for i in range(12):
    r.shot("23-r%02d"%i); b_=burns(); show(i,"T",vals("get %s._clock.T"%RU)[0],"burning",b_,"lum",lum("23-r%02d"%i)); 
    if b_=="False":
        n+=1
        if n>2: break
    T=float(vals("get %s._clock.T"%RU)[0].split()[0])
    if T>5: g.run(*jump(1.5))
    g.run("wait 1")
g.run(*jump(1.47)); 
if vals("get %s._clock.Paused"%RU)[0]!="True": g.run(TOG)
g.run("wait 1"); look("23-out"); flyto("23-out-fly",-184.3,55.4,1011.4); end(); r.shot("23-esc0"); g.run("wait 1.5"); r.shot("23-esc1"); show("after ESC",burns(),lum("23-esc0"),lum("23-esc1"),errs(m))
q=g.run("type weaponFireParticleController all max=10",errors_ok=True)[0]; show("loose flames:",*[l.strip()[:120] for l in q.lines])
