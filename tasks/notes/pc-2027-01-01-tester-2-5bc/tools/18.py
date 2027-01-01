r.step="5b-7"; W0=(636.18,-709.19); SID="e2e-5b-noose"; BB.clean(r); at=[None]
def ready(r): at[0]=up("TrapRope",636,-711); return M.to_start(r)
def far(n): return lambda r,out:(g.run(BB.ALL.probe("Stand",648,-700,0),"wait 0.6","tp 648 95.6 -707 270","wait 1.2",*S.tilt(-15)),g.run("wait 0.5"),S.moment(r,out,n))
def spring(r,out): show("sprung",BB.call(r,"trapTrigger",*at[0],"SprungTrap",within=9)); g.run("wait 3")
out=S.film(r,SID,[(1.5,far("n-set"),None),(0,spring,None),(0,far("n-sprung"),None),(0,("wait 0.5",),"end")],state={"hands":True,"prepare":ready})
mk=S.show(r,SID); S.beside(r,out,("n-set","n-sprung"),"the noose from 12 m: its ropes",crop=None); S.over(r,mk)
