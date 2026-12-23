"""ff.py <commit> <probe n> [runs] [secs]: puts the build in, starts the game, then runs of ~33 s with four cannibals at t28 flat; the frames of 10 ms or more in the second before the finish (walking) and in the second of the finish (walking in)"""
import subprocess,sys,b,re,quick,os,time
c,n=sys.argv[1:3]; N=int(sys.argv[3]) if len(sys.argv)>3 else 3; secs=float(sys.argv[4]) if len(sys.argv)>4 else 26
def r(*a): x=subprocess.run([sys.executable]+list(a),capture_output=True,text=True,errors="replace"); print(a[0],(x.stdout+x.stderr).strip()[-160:],flush=True)
if n!="-":
    r("mcp.py","game","action=close"); r("dll.py",c)
    cf=r"C:\ForestCopies\2\BepInEx\config\com.deter.forestoverlay.cfg"; d=open(cf,"rb").read(); open(cf,"wb").write(d.replace(b"RecordActors = false",b"RecordActors = true"))
    r("mcp.py","game","action=launch"); r("slot.py","4"); r("ldr.py",n); open("n.txt","w").write(n)
n=open("n.txt").read().strip(); P="call static:RD"+n; S="s-28a000000008"; FT="call static:ForestOverlay.Game.FrameTimer Spikes"; GC="call static:System.GC CollectionCount 0"
b.run("set static:Cheats GodMode true\nset static:Cheats NoEnemies false\nset static:ForestOverlay.Game.FrameTimer SpikeMs 10\nset static:TheForestAtmosphere Instance.TimeOfDay 30\ncall static:TheForest.Utils.Scene WeatherSystem.AllOff",30)
for i in range(N):
    pos=os.path.getsize(quick.LOG)
    o=b.run("\n".join(["select "+S,"restart "+S,"waitidle 20","wait .5","axis Vertical 1 .9","wait 1","tp 655 95.3 -686 0",P+"Kd Spawn amount_male=4 660 -680","wait 2",P+"Tr WakeAll 75","wait %g"%secs,"tp 650 95.3 -674 0","wait 1.2",FT,"axis Vertical 1 .6","wait .7",GC,FT,"axis Vertical 1 2.2","wait 2.3",GC,FT,"shot ff%d"%i,"wait 4",FT]),80)
    x=[" ".join(r).split("returned ")[-1] for q,r in o if q in(FT,GC)]
    f=lambda s:re.findall(r"(\d+) ms",s.split(":",1)[1]) if ":" in s else []
    L=open(quick.LOG,"rb").read()[pos:].decode("utf-8","replace")
    m=re.search(r"finished[^\r\n]*?(\d\d:\d\d\.\d+)",L); rs=re.search(r"Results panel: [^\r\n]{0,40}",L)
    print(c,"run",i+1,"| finish",m and m[1],rs and rs[0][:30],"| walking",f(x[2]) if len(x)>2 else x,"| finish window",f(x[4]) if len(x)>4 else x,"| 4 s after",f(x[5]) if len(x)>5 else "","| GC",[re.findall(r"\d+",q)[:1] for q in (x[1:2]+x[3:4])],flush=True)
    for l in L.splitlines():
        if re.search(r"xception|\[Error|\[Warn",l): print("LOG",l[:200])
