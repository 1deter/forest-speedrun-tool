# the same replay with no fire of the watcher's own standing there, and the own fire put back unlit
def live(w): show(w,[l[:90] for l in g.run("tp 654 95.3 -714 0","wait 0.5","type Fire2 5 max=3",errors_ok=True)[2].lines],[l[:90] for l in g.run("type ParticleSystem 5 max=6",errors_ok=True)[0].lines])
live("own, as the run left it"); BB.clean(r); live("after the way back to the clean state")
out=S.known(r,"e2e-6-fire"); mk=S.show(r,"e2e-6-fire"); S.beside(r,out,("dark","dark2","burns"),"the built fire again, the watcher's own gone",tag="nf"); S.over(r,mk)
o=R28.options(r); show("own field of view",o.fov(r),g.get(*R28.LENS.split(" ")),g.run("call static:UnityEngine.PlayerPrefs GetFloat Fov -1")[0].lines)
