# T-1344 watched: at the own setting, then at 75; the field of view read at each moment; out with the book open
SID="e2e-6-view"; L_=R28.LENS; PR=R28.PREFERENCE; out=S.known(r,SID); N=("walks","book","shut","bow","cam-held","cam-up","bag")
RL="get %s._replayCam.Camera.fieldOfView"%S.runner(r); had=g.get(PR,"Fov"); show("own",had)
def deg(v):
    o={}
    for n in N: q=g.run(*S.stand(r,out["at"][n]["t"]),RL,"get "+L_,"get static:UnityEngine.Camera main.fieldOfView",errors_ok=True)[-3:]; o[n]=[S.number(k) for k in q]
    show(v,o)
mk=S.show(r,SID); S.beside(r,out,N,"at the run's setting"); deg("own 95")
S.view(r,"ThirdPerson"); deg("third person"); S.view(r,"FirstPerson"); S.over(r,mk)
r.undo("set %s Fov %s"%(PR,had),"set %s %s"%(L_,had)); g.run("set %s Fov 75"%PR,"set %s 75"%L_,"wait 0.5")
mk=S.show(r,SID); S.beside(r,out,N,"the own setting at 75",tag="at75"); deg("own 75")
g.run(*S.stand(r,out["at"]["book"]["t"])); S.lib(r).leave(r)
show("after, out of the open book:",g.run("get "+L_,"get static:UnityEngine.Camera main.fieldOfView","get %s Fov"%PR,errors_ok=True)[0].lines,g.get(PR,"Fov"),g.get(*L_.split(" ")))
show("log",[l[-150:] for l in r.said(mk).splitlines() if "field of view" in l]); g.run("set %s Fov %s"%(PR,had),"set %s %s"%(L_,had))
