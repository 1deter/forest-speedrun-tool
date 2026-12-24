import sys; W_=sys.argv[1]; X="".join(sys.argv[2:]); sys.argv=["z5","x"]
from z5 import *
if W_=="rec":
    open(os.path.join(SEG,"zz-dive.txt"),"w").write("[segment]\nid       = zzd\nname     = zzd\ncategory = zz\nspawn    = 250 95.05 -693 270 0\nstart    = box 250 95 -693 3 60 3\nend      = box 200 95 -693 3 200 30\n"); R(["call %s.Reload"%PR,"go zzd","wait 4","select zzd"]); m=mark()
    z("call static:Zp1 Go 235 -693 20",show=False); R(["wait 1","tp 330 33 1405 0","wait 4","shot d_a","wait 2"]); print(P()); R(["tp 330 33 1405 180","wait 3","shot d_b","wait .5","tp 235 78 -693 270","wait 1"])
    z("call static:Zp1 Go 197 -693 20",show=False); time.sleep(3.5); since(m,"finished|aborted")
else:
    TG=sys.argv[1] if len(sys.argv)>1 else W_
    print("before",z("call static:Zr1 Left 330 1405 60",show=False)[-200:-60])
    if W_=="off": R(["set %s._farViewsCfg.Value false"%M])
    R(["go zzd","wait 4","select zzd"]); m=mark(); watch(); play(); t0=time.time(); o=[]
    for at,n in((6.0,"a"),(12,"b")):
        while time.time()-t0<40 and float(G(M+"._clock.T"))<at: time.sleep(.1)
        R(["shot d_%s_%s"%(W_+X,n)]); print("T",G(M+"._clock.T"),"cam",G("camera Transform.position"),z("call static:Zr1 Left 330 1405 60",show=False)[-300:-60])
    esc(); since(m,"xception|far views|not started"); R(["set %s._farViewsCfg.Value true"%M])
