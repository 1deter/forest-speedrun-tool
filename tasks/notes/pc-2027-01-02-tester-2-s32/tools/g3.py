# at the platform's own rope: where E takes it
def at_c(dx,dz,yw,ti=0): g.run("tp %.2f %.2f %.2f %d"%(p_[0]+dx,p_[1]+.6,p_[2]+dz,yw),"wait 1",*S.tilt(ti)); g.run("wait .3")
OK=None
for k,q in enumerate(((0,-1.1,0),(0,-.7,0),(1.0,0,270),(0,1.1,180))):
    at_c(*q); r.shot("g3-%d"%k); K(0x12,.8); s_=ln("get %s CraneTrigger._state"%c)[0]; show(q,s_[-22:],me())
    if "Idle" not in s_: OK=q; break
sheet4("g3",["g3-%d"%i for i in range(k+1)])
