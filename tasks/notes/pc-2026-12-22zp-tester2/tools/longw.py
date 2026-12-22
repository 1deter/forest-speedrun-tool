"""longw.py <tag> <file or online>: WATCH the run at its own speed to the end, a shot of it at each live time (the clock is only read); then what stands at the end"""
import b,sys,json,re,time,quick,os
tag,f=sys.argv[1:3]; pre=sys.argv[3] if len(sys.argv)>3 else "v"; n=open("n.txt").read().strip(); P="call static:RD"+n; S="s-16a000000001"; T=json.load(open("../out/%s.json"%tag))["T"]
def q(L,t=60): return b.run("\n".join(L),t)
def st():
    r=" ".join(q([P+"Rep State"])[0][1]); m=re.search(r"cam (\w+).* t ([\d.]+)",r); return (m[1],float(m[2])) if m else (r,-1)
pos=os.path.getsize(quick.LOG)
if f!="online":
    q(["select "+S,"restart "+S,"waitidle 20","wait 1"]); print(q([P+"Rep Watch %s %s"%(f.replace("\\","/"),S),"wait .3"])[0][1][0][:200])
q([P+"Rep View FirstPerson"])
got={}
for k,t in T.items():
    if k=="l9": continue
    while True:
        c,x=st()
        if c!="True": print("camera off at",x); break
        if x>=t-.45: break
        time.sleep(max(.02,min(3,t-.45-x-.25)))
    q(["shot "+pre+k,"wait .05"]); got[k]=x; print(k,"live %.2f seen %.2f"%(t,x),flush=True)
time.sleep(3.5); print("end",st()); q(["shot %send"%pre,"wait .3"]); time.sleep(2); print("2 s later",st())
for l in open(quick.LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines():
    if re.search(r"xception|\[Error|\[Warn|Replay|Recording|nline",l) and "Bridge #" not in l: print("LOG",l[:260])
