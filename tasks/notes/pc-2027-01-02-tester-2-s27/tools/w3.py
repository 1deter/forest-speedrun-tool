SWW="static:ForestOverlay.Game.SceneWatch"; show("sweep",[S.value(a) or a.error for a in g.run(*["get %s %s"%(SWW,f) for f in ("_reach","_filled","_swept","Things.Count","Roots.Count","Named.Count")],errors_ok=True)])
A=OO["at"]; S.show(r,"e2e-s27-water"); S.view(r,"FirstPerson"); W3={}
def skins(h):
    o=[]
    for c in [re.search(r"#-?\d+",l).group(0) for l in g.run("inspect %s"%h)[0].lines if re.search(r"#-?\d+ \w*ish",l) and "Overlay" not in l][:1]:
        p_=S.PLACE.search(g.run("get %s Transform.position"%c)[0].lines[0]).groups()
        for q in [re.search(r"#-?\d+",l).group(0) for l in g.run("inspect %s"%c)[0].lines if "Skinned" in l and "#" in l][:1]: o=[S.value(g.run("get %s SkinnedMeshRenderer.sharedMesh.name"%q)[0]),[round(float(v),1) for v in p_]]
    return o
for n in ("flock","flock2","live","a0","a1","a5","b0","b1","b3"):
    g.run(*S.stand(r,A[n]["t"])); g.run("wait 0.2"); r.shot("w3-"+n); W3[n]=cop(); show(n,len(W3[n]),sorted(k.strip() for _,k,_ in W3[n]))
    if n in("live","a0","a1","a5"): show(n,[skins(h) for h,k,_ in W3[n] if "ish" in k])
x.leave(r)
small2("w3",["run-flock","w3-flock","run-live","w3-live","run-a0","w3-a0","run-a1","w3-a1","run-a5","w3-a5"])
small2("w4",["run-b0","w3-b0","run-b1","w3-b1","run-b3","w3-b3","run-flock2","w3-flock2"],760)
