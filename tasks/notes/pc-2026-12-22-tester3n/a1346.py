"""a1346.py: part A of T-1346: real keys held through a restart; state, clock and place after each"""
import act,b,quick,os,re,time,sys
P="BepInEx_Manager OverlayPlugin._host._modules[practicerun]._timer.Run.Recorder"; K={"W":"11","S":"1f","Sh":"2a","E":"12","Sp":"39","C":"1d"}
def st():
    t=" ".join(x for c,r in b.run("get %s.State\nget %s.Elapsed\nget player Transform.position\nget static:UnityEngine.Time timeScale"%(P,P),30) for x in r if "__done" not in x)
    return " ".join(re.findall(r"= ([^=]+?)(?:  \(|$| (?=\w+ =))",t)) or t[:300]
def step(name,text,pos0=None):
    p=os.path.getsize(quick.LOG); act.run(text); s=st(); l=open(quick.LOG,"rb").read()[p:].decode("utf-8","replace").splitlines()
    print("##",name,"|",s); [print("    ",x[24:190]) for x in l if re.search(r"hold ended|held after|Hold:|clock|first-input|xception|\[Error|aborted|started|landing",x) and "Bridge" not in x]
if __name__=="__main__":
    which=sys.argv[1:]
    if "hold" in which:
        for i in range(5): step("W held %d"%(i+1),"down 11\nkey 41\nsleep 1.6\nup 11\nsleep .1")
        step("S held","down 1f\nkey 41\nsleep 1.6\nup 1f\nsleep .1"); step("W+Shift held","down 2a\ndown 11\nkey 41\nsleep 1.6\nup 11\nup 2a\nsleep .1")
    if "tap" in which:
        step("nothing","key 41\nsleep 2.5"); step("tap W","key 11 .12\nsleep .6")
        for n,k in(("space","39"),("crouch ctrl","1d")): step(n+" wait","key 41\nsleep 1.5"); step(n,"key %s .1\nsleep .6"%k)
        step("click wait","key 41\nsleep 1.5"); step("left click","here left\nsleep .6")
        step("abort run, W held: run","key 41\nsleep 1.4\ndown 11\nsleep .8"); 
