CAM="call %s %s._replayCam.Place %%.2f,%%.2f,%%.2f %%d %%d"%(e2e.PLUGIN,g.mod("practicerun"))
def over_(at,up=3.4,back=3.4,pitch=45): g.run(CAM%(at[0]+back,at[1]+up,at[2],pitch,270),"wait 0.4")
def drawn(at,m=6):
    o=[]
    for k in("SkinnedMeshRenderer","MeshRenderer"):
        for l in g.run("type %s 9999 max=3000"%k,errors_ok=True)[0].lines:
            if re.search("ForestOverlay",l) and re.search("Dummy|dummy|ragdoll|tortoise|mutant|Body",l): 
                q=s.PLACE.search(l); o.append(l.strip()[:150])
    return o
def mv(h,at,d): g.run("set %s Transform.position %.2f,%.2f,%.2f"%(h,at[0],at[1]+.1,at[2]+d))
def rep(tag,times=("body","animal","later")):
    view_from(KB["at"]); pic(tag+"-b-before"); view_from(KA["at"]); pic(tag+"-a-before"); m=r.mark(); s.show(r,W)
    s.view(r,"FirstPerson")
    for n in times: g.run(*s.stand(r,out["at"][n]["t"])); pic(tag+"-fp-"+n)
    s.view(r,"Free"); over_(KB["at"]); pic(tag+"-b-free"); over_(KA["at"]); pic(tag+"-a-free")
    show("copies",*["\n  "+l for l in drawn(KB["at"])]); x.leave(r); view_from(KB["at"]); pic(tag+"-b-after"); show("LOG",*["\n  "+l for l in seen(m)]); show("own bodies at",pos(KB["h"]),pos(KA["h"]))
