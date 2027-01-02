# T-1255: a film in the sharks' water, then WATCH with the own body free; who holds it, where are copy and own sharks
P39=__import__("pathlib").Path(__import__("glob").glob(str(e2e.ROOT/"tests/rounds/39_*.py"))[0]).stem; m39=r.shared(P39); ME="static:TheForest.Utils.LocalPlayer"; RC=S.runner(r)
o1=S.film(r,"e2e-s22-shark",[(1.5,m39.at_place(m39.SHARK,"sea",looks=2,gap=8,pitch=5),None),(0,("wait 0.5",),"end")],state={"hands":True}); show(sorted((round(v["t"],1),k) for k,v in o1["at"].items()),S.recorded(o1,"actors")[:2])
mk=S.show(r,"e2e-s22-shark"); g.run(*S.stand(r,o1["at"]["sea-1"]["t"])); show(m39.copies(r),[l[:190] for l in g.run("find ForestOverlay_Actor_animal:shark",errors_ok=True)[0].lines][:3])
show("own sharks",[(q[0],tuple(round(c) for c in q[1])) for q in S.nearest(r,"Fish",300,"shark")][:5]); show("body",g.run("get player transform.position")[0].lines)
S.view(r,"Free"); r.shot("free"); g.run("axis Vertical 1 1","wait 1.2"); show("body after W",g.run("get player transform.position")[0].lines,"cam",g.run(S.camera(r))[0].lines)
