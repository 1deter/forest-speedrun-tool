t0=time.time(); mk=r.mark(); o4=r.shared("41_game_options"); O=o4.O; PR=o4.PREFS
o4.open_options(r,"gameplay"); g.run("wait 0.5"); pic("v0")
nn=int(g.get(O,"SliderCount") or 0); show([(i,g.get(O,"Sliders[%d].Spec.Key"%i)) for i in range(nn)])
b("fields %s"%PR.replace("static:","static:")) if False else None
show([(k,(lambda q:"ERR" if q.error else S.value(q))(g.run("get %s %s"%(PR,k),errors_ok=True)[0])) for k in ("Volume","MusicVolume","MouseSensitivityX","Fov")]); show(o4.tracks(r.shared("pages").take(r,"v1",1)))
words("v1w"); show("errs",errs(mk),round(time.time()-t0))
