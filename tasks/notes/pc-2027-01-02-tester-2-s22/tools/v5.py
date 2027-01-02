import math
mk=r.mark(); DX=(-825.01,881.83); a=st4()
for (ox,oz) in ((-0.6,-0.9),(0.9,-0.6),(0.6,0.9),(-0.9,0.6)):
    yaw=math.degrees(math.atan2(-ox,-oz))%360; g.run(*GO(DX[0]+ox,111.3,DX[1]+oz,round(yaw)),*S.tilt(50),"wait 0.9")
    for p_ in (50,35): g.run(*S.tilt(p_),"wait 0.3"); n_="v5-%d%d"%(round(ox*10),p_); r.shot(n_) if p_==50 else None; g.run("press Take","wait 1"); a=st4()
    show((ox,oz),S.value(g.run("get player Transform.position")[0]),a,n_)
    if a[2]!="0": break
r.shot("v5-got"); show(T_(),[l[:140] for l in r.said(mk).splitlines() if "rawing" in l][:3],errs(mk))
