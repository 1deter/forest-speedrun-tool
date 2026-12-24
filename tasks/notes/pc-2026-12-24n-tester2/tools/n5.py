import sys; W=sys.argv[1]
from z import *
x,zz=386,1062; I="zzq"; ST=lambda:str(g(M+"._timer.Status"))
def pl(): return int(re.search(r"pool near (\d+)",left(x,zz)).group(1))
def times(m,lim=25):
    t0=time.time(); o=[]
    while time.time()-t0<lim:
        o.append("%.1f:%d"%(time.time()-t0,pl()))
        if "asked again" in open(LOGF,"rb").read()[m:].decode("utf8","replace"): o.append("asked again %.1f"%(time.time()-t0)); break
        time.sleep(.3)
    print(" ".join(o),"| at the end",pl(),flush=True)
def far():
    cmpbest("Last"); watch(); D=float(str(g(C+".Duration")).split()[0]); at=16.2; seek(at-5); play()
    if not on(): R('shot nocam'); shot('nocam'); sys.exit('no camera: '+ST())
    while T()<at: time.sleep(.05)
    play(True); R("shot far"); print("T",T(),"plants",pl(),"cam",G.get("camera","Transform.position"),flush=True)
if W=="hold":
    R("restart "+I,"waitidle 30","wait 1.5","tab close",timeout=60); print(ST()); far(); m=mark(); esc("shot h0"); time.sleep(1); print("after ESC",ST(),"scale",G.get("static:UnityEngine.Time","timeScale"),"plants",pl()); time.sleep(19); print("20 s later",pl(),ST()); R("shot h1","axis Vertical 1 .3"); times(m); print(ST()); R("shot h2"); n=["far","h0","h1","h2"]
if W=="quick":
    R("restart "+I,"waitidle 30","wait 1","tab close",timeout=60); far(); m=mark(); esc(); time.sleep(.7); print("before the Quick load",pl()); R("restart "+I,"waitidle 30","axis Vertical 1 .3",timeout=60); times(m); R("shot q1"); n=["far","q1"]
if W=="off":
    R("go zzq","wait 1","tp 750 %.1f -693 270"%(gy(750,-693)+2.4),"wait 6","select "+I,"tab close","shot o0"); p0=pos(); a=plants("o_a"); far(); m=mark(); esc("shot o1"); R("wait .1","shot o2"); print("stood",p0,"now",pos()); times(m); R("shot o3"); n=["o0","o1","o2","o3"]
shot(*n); sheet(n,"n5_%s.jpg"%W,w=800); since(m,"far views|xception|hold ended|held after|\\[Error")
