from z import *
X=250; Z=-693
def spot(i,sp,st,en,extra=""):
    old=SEGF.read_text() if SEGF.exists() else ""
    old="".join("[segment]"+x for x in old.split("[segment]")[1:] if not re.search(r"id *= %s\n"%i,x))
    SEGF.write_text(old+"[segment]\nid       = %s\nname     = %s\ncategory = zz\nspawn    = %s\nstart    = %s\nend      = %s\n%s\n"%(i,i,sp,st,en,extra)); R("call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload")
def spots():
    y=gy(X,Z); print("ground",y)
    b=lambda x,w=3: "box %s 74 -693 %s 60 60"%(x,w)
    sp="%s %.2f -693 270 0"%(X,y+2.1)
    spot("r5in",sp,"event first-input",b(238)); spot("r5zone",sp,"box %s 74 -693 3 60 3"%X,b(238))
    y2=gy(262,-685); spot("r5far","262 %.2f -685 90 0"%(y2+2.1),"event first-input",b(238)); spot("r5air","%s %.2f -693 270 0"%(X,y+14),"event first-input",b(238))
def samp(n):
    """n pairs: the clock and the place, a frame each"""
    l=[]
    for _ in range(n): l+=["get %s %s._timer.Run.Recorder.Elapsed"%(P,M),"player"]
    return l
def rd(bs):
    o=[]; c=None
    for b in bs:
        if "Elapsed" in b.cmd: c=float(e2e.parse_value(b.lines[0]).split()[0])
        elif b.cmd=="player":
            v=re.search(r"\(?(-?[\d.]+), (-?[\d.]+), (-?[\d.]+)",b.lines[0]); o.append((c,tuple(float(q) for q in v.groups())))
    return o
if __name__=="__main__" and sys.argv[1:]==["none"] and A0==["spots"]:
    spots(); print(R("player")[0].lines[:3]); print([l[:100] for l in R("spots")[0].lines if "r5" in l])
