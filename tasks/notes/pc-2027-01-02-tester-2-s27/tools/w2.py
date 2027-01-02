n="fishes"; g.run(*S.stand(r,A[n]["t"]))
for h,k,_ in cop():
    if "ish" not in k: continue
    c=[re.search(r"#-?\d+",l).group(0) for l in g.run("inspect %s"%h)[0].lines if re.search(r"#-?\d+ \w*ish",l) and "Overlay" not in l][:1]
    t=[l.strip()[:80] for l in g.run("inspect %s"%c[0])[0].lines if "#" in l][1:] if c else []
    m=[x_ for x_ in t if "Skinned" in x_ or "Mesh" in x_]; u_=[re.match(r"#-?\d+",x_).group(0) for x_ in m]
    show(k,h,t if not m else "",[S.value(g.run("get %s SkinnedMeshRenderer.sharedMesh.name"%q,errors_ok=True)[0]) for q in u_],g.run("get %s Transform.position"%c[0])[0].lines if c else "")
x.leave(r); show("out",me())
def small2(o,pairs,w=620):
    a=[Image.open(r.folder/(p_+".png")).convert("RGB") for p_ in pairs]; h_=int(a[0].height*w/a[0].width); s_=Image.new("RGB",(w*2,h_*((len(a)+1)//2)))
    for i,k in enumerate(a): s_.paste(k.resize((w,h_)),(i%2*w,i//2*h_))
    s_.save("C:/ForestCopies/s27-%s.jpg"%o,quality=82)
small2("w1",["run-fishes","w1-fishes","run-k0","w1-k0","run-k1","w1-k1","run-k5","w1-k5"])
