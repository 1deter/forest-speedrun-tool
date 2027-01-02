for n,p_ in (("plain",R31.PLAIN),("meadow",R31.MEADOW),("fern",FERN)):
    g.run(R31.at(p_),"wait 5"); tt=S.nearest(r,"TreeHealth",90); ll=S.nearest(r,"LOD_Trees",40)
    show(n,round(x.flat(p_,(650,95,-693))),"m off: TreeHealth",len(tt),tt[:2],"LOD_Trees",len(ll),ll[:3])
b("get %s CurrentLodTransform"%ll[0][0],"fields %s LOD_Trees"%ll[0][0])
