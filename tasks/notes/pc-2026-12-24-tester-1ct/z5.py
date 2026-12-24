"""z5.py: T-1226 step 5: restores around a replay; each Snap compared with the same restore without a replay"""
from zl import *
PR_=PR; SP["zz5"]=(250,-48)
def zz5(keep=False):
    t="[segment]\nid       = zz5\nname     = zz5\ncategory = zz\nspawn    = 250 95.05 -693 270 0\nstart    = box 250 95 -693 3 60 3\ncheck    = box 100 95 -693 3 200 30\nend      = box -48 95 -693 3 200 30\n%s\n"%("keep     = loaded\n" if keep else "")
    open(os.path.join(SEG,"zz-five.txt"),"w").write(t); R(["call %s.Reload"%PR_])
def probe2(): z("call static:System.Reflection.Assembly LoadFrom "+O+"/../mp/zq/out/Zq1.dll","set %s._probe._allTypes null"%BR,"call %s._probe._typeCache.Clear"%BR,show=False); print(z("call static:Zq1 Pools",show=False)[:600])
def near(n):
    z("call static:Zp1 Plants %s/%s.pl"%(O,n),show=False); p=[float(v) for v in re.findall(r"-?[\d.]+",P())][:3]; c={}
    for l in open(O+"/%s.pl"%n):
        a=l.split("|"); q=[float(v) for v in re.findall(r"-?[\d.]+",a[3])]
        if (q[0]-p[0])**2+(q[2]-p[2])**2<60**2: c[a[0]]=c.get(a[0],0)+1
    return p,c
def two(n):
    time.sleep(1); snap(n+"_1"); time.sleep(9); snap(n+"_10"); p,c=near(n); print("  at",[round(v) for v in p],"plants within 60 m by zone",sorted(c.values()),"HP",G("static:TheForest.Utils.LocalPlayer Stats.Health")); return c
if __name__=="__main__":
    w=sys.argv[1]
    if w=="set":
        zz5(); R(["go zz5","wait 3","select zz5"]); probe2(); m=mark()
        z("call static:Zq1 Cap","waitidle 30","wait 1"); since(m,"start state|avestate|xception"); print(R(["spots zz5"])[-200:])
        rec("zz5"); print(G(M+"._clock.Duration"))
    def left(n): print("  ",re.findall(r'returned "(.*)"',z("call static:Zq1 Left 250 -693 70",show=False))[:1])
    def rst(): t=time.time(); R(["restart zz5","waitidle 30"]); print("  restart %.1f s"%(time.time()-t))
    def cmp(a,b): diff(a+"_1",b+"_1"); diff(a+"_10",b+"_10")
    if w in("q","k"):
        zz5(w=="k"); R(["select zz5"]); m=mark()
        print("base"); rst(); c0=two(w+"0"); rst(); two(w+"0b"); cmp(w+"0",w+"0b"); left(0)
        for k,esc_first in(("1",True),("2",False)):
            print("ESC then RESTART" if esc_first else "RESTART while it plays"); watch(); seek(1); play(); time.sleep(7); print("  T",G(M+"._clock.T"),"cam",G("camera Transform.position")); 
            if esc_first: esc(); time.sleep(.5)
            rst(); print("  camera on",on()); c=two(w+k); cmp(w+"0",w+k); left(0); print("  zones near lost:",[x for x in c0 if x not in c])
        since(m)
    if w in("c","s"):
        m=mark()
        if w=="c":
            zz5(); R(["set %s._cpCapture.Value true"%M,"restart zz5","waitidle 30"]); rec("zz5"); R(["waitidle 10"]); act=["call %s.RestartFromCheckpoint 0"%M,"wait .3","waitidle 30"]
        else: R(["restart zz5","waitidle 30","capture zzsv","waitidle 30"]); act=["restore zzsv","waitidle 30"]
        def go(): t=time.time(); R(act); print("  load %.1f s at"%(time.time()-t),P())
        go(); c0=two(w+"0"); print("while it plays"); watch(); seek(6); play(); time.sleep(3.5); print("  T",G(M+"._clock.T"),"cam",G("camera Transform.position")); go(); print("  camera on",on()); c=two(w+"1"); cmp(w+"0",w+"1"); left(0); print("  zones near lost:",[x for x in c0 if x not in c]); since(m,"far views|xception|not all|not put back|heckpoint|avestate")
