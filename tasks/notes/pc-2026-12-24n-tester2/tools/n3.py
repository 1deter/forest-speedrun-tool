import sys; W=sys.argv[1]; I,x,zz=sys.argv[2],float(sys.argv[3]),float(sys.argv[4])
from z import *
def pl(): return int(re.search(r"pool near (\d+)",left(x,zz)).group(1))
AT=float(sys.argv[5]) if len(sys.argv)>5 else None
def far(pre=10):
    R("go "+I,"wait 2","select "+I,"tab close"); cmpbest("Last"); b=pl(); watch(); D=float(str(g(C+".Duration")).split()[0]); D=(AT+.4) if AT else D; seek(D-pre); play()
    while T()<D-.4: time.sleep(.05)
    play(True); R("shot FAR"); shot("FAR"); print("T",T(),"plants before",b,"at the end of the replay",pl(),"cam",G.get("camera","Transform.position"),flush=True)
def times(m,lim=30):
    t0=time.time(); o=[]
    while time.time()-t0<lim:
        o.append("%.1f:%d"%(time.time()-t0,pl()))
        if "asked again" in open(LOGF,"rb").read()[m:].decode("utf8","replace"): o.append("asked again %.1f"%(time.time()-t0)); break
        time.sleep(.3)
    print(" ".join(o),"| at the end",pl(),flush=True)
if __name__=="__main__":
    far(); m=mark()
    if W=="esc": esc("shot E0"); times(m); R("shot E1"); shot("E0","E1"); sheet(["E0","E1"],"E.jpg",w=900)
    if W=="again":
        esc(); time.sleep(4.2); print("while it runs",pl()); watch(); time.sleep(3); print("cam",on(),"T",T()); esc(); times(m)
    if W=="pause":
        esc(); time.sleep(1); R("call static:TheForest.Utils.LocalPlayer Inventory.TogglePauseMenu","wait 1","shot P0"); a=pl(); time.sleep(8); b=pl(); print("menu open",G.get("static:UnityEngine.Time","timeScale"),"plants",a,"-> 8 s later",b); R("press Esc","wait .5","shot P1"); print("closed",G.get("static:UnityEngine.Time","timeScale")); times(m); shot("P0","P1"); sheet(["P0","P1"],"P.jpg",w=900)
    since(m)
