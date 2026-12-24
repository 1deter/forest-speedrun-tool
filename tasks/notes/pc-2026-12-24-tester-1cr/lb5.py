from dg import *
key(SC["v"]); time.sleep(.4)
R(["set %s._replayCam._pos 73.9,91.2,-717.5"%M,"set %s._replayCam._yaw 0"%M,"set %s._replayCam._pitch 12"%M,"wait .5"]); o=[]
for a in ((2560,1440),(1920,1080)):
    RES(*a); pt(a[0]*.5,a[1]*.75); n="lz%d"%a[1]; S(n,None,1300,.3); o.append(n); print(a,G(M+"._labelCount"))
grid(o,"LZ",2,800); key("01"); time.sleep(.4); RES(2560,1664)
