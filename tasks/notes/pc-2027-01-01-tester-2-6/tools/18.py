# the field of view 13 dragged was kept by the game's BACK: put back with the page open, BACK keeps it
o=R28.options(r); show("before",o.fov(r)); o.open_options(r,"display"); o.reset_fov(r,95.0); r.shot("fov-back"); r.real("click",0.1,132,1001); g.run("wait 1"); o.shut(r)
show("after",o.fov(r),g.get(*R28.LENS.split(" ")),"stored",[g.run('call static:UnityEngine.PlayerPrefs GetFloat %s -1'%k,errors_ok=True)[0].lines[:1] for k in ("Fov","FOV","Fov_v2","fov")])
