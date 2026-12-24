import sys; A0=sys.argv[1:]; sys.argv=["x","none"]
from lib import *
import json
M=G.mod(ab.RECORDER); C=M+"._clock"; O="C:/ForestCopies/t68/out"; LOGF=Path(r"C:\ForestCopies\2\BepInEx\LogOutput.log")
SEGF=e2e.CONFIG/"segments"/"zz.txt"; LPL="call static:TheForest.Utils.LocalPlayer "; SAVE=Path(os.environ["USERPROFILE"])/"AppData/LocalLow/SKS/TheForest/0/SinglePlayer/Slot5"
def R(*l,**k): return G.run(*l,errors_ok=True,**k)
def z(*l,show=True,**k):
    r=R(*l,**k); o=[]
    for b in r:
        v=said(b) if b.lines and not b.error else "ERR %s"%b.error
        o.append(v)
        if show and (b.error or "returned" in " ".join(b.lines)): print("   ",b.cmd[:60],"->",str(v)[:260],flush=True)
    return o
def g(p): return G.get(P,p)
def pos(): return tuple(round(v,1) for v in G.pos())
def dll(): R(*["call static:System.Reflection.Assembly LoadFrom C:/ForestCopies/t68/dll/%s.dll"%n for n in ("Zp1","Zs1","Zv1","Zq1","Hq4","Hq5","Ty1","Ty2","Mt2","Kd1")],"set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear")
def cheat(c=True): R(*["set static:Cheats %s %s"%(k,v) for k,v in (("GodMode","true"),("InfiniteEnergy","true"),("NoEnemies","true"),("Creative","true" if c else "false"))],"tab close")
def snap(n): return z("call static:Zs1 Snap %s/%s.txt"%(O,n),show=False)[0]
def rd(n): return {l.split("|")[0]:l.split("|")[1:] for l in open(O+"/%s.txt"%n).read().splitlines()}
def diff(a,b):
    A,B=rd(a),rd(b); d=[k for k in B if A.get(k,[0]*4)[1:3]!=B[k][1:3]]; ff=lambda x:x[2].split("-").count("FF")
    print("== %s -> %s: %d of %d zones differ, taken marks %d -> %d"%(a,b,len(d),len(B),sum(map(ff,A.values())),sum(map(ff,B.values()))),[(k,A[k][0],A[k][1],ff(A[k]),"->",B[k][1],ff(B[k]),A[k][3],B[k][3]) for k in d[:6]],flush=True); return d
def mark(): return LOGF.stat().st_size
def since(m,pat="far views|xception|not all|not put back|a save during|plant|meat|clock|put back"):
    with open(LOGF,"rb") as f_: f_.seek(m); t_=f_.read().decode("utf-8","replace")
    n=0
    for l in t_.splitlines():
        if re.search(pat,l) and "Bridge #" not in l and n<25: n+=1; print("  LOG",l[:330].split("]",1)[-1].strip(),flush=True)
def on(): return str(g(M+"._camOn"))=="True"
def T(): return float(str(g(C+".T")).split()[0])
def watch(run=None):
    R("call %s %s.ToggleReplayCamera"%(P,M))
    for _ in range(60):
        if on(): break
        time.sleep(.2)
    print("  cam",on(),"T",g(C+".T"),"of",g(C+".Duration"),flush=True)
def play(p=False): R("set %s %s.Paused %s"%(P,C,str(p).lower()))
def seek(t_): R("set %s %s._camSnap true"%(P,M),"set %s %s.T %.2f"%(P,C,t_))
def esc(*more): return R("call %s %s.ToggleReplayCamera"%(P,M),*more)
def slot(): return re.search(r"#-?\d+",R("type SaveSlotSelectionScreen 5000 all")[0].lines[0]).group(0)
def saveline(h): return ["call %s SaveSlotSelectionScreen.OnSlotSelection Slot5"%h]
def saved(t0): 
    q_=SAVE/"__RESUME__"; ok=q_.stat().st_mtime>t0; print("  saved",ok,flush=True); return ok
def load(c=True): e2e.to_title(t); e2e.load_slot(t,5); dll(); cheat(c); print("loaded",pos(),flush=True)
def spot(i,sp,st,en,extra=""):
    old=SEGF.read_text() if SEGF.exists() else ""
    old="".join("[segment]"+x for x in old.split("[segment]")[1:] if not re.search(r"id *= %s\n"%i,x))
    SEGF.write_text(old+"[segment]\nid       = %s\nname     = %s\ncategory = zz\nspawn    = %s\nstart    = box %s\nend      = box %s\n%s\n"%(i,i,sp,st,en,extra)); R("call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload")
def gy(x,zz): return float(re.search(r"-?[\d.]+",z("call static:Zs1 Gy %s %s"%(x,zz),show=False)[0]).group(0))
def go(x,zz,v): z("call static:Zp1 Go %s %s %s"%(x,zz,v),show=False)
def left(x,zz,r=80): return z("call static:Zs1 Left %s %s %s"%(x,zz,r),show=False)[0]
def shot(*n): shots(Path(O),list(n))
def sheet(names,out,w=640,c=2):
    from PIL import Image,ImageDraw
    h=w*9//16; o=Image.new("RGB",(c*w,-(-len(names)//c)*h))
    for i,k in enumerate(names): im=Image.open(O+"/%s.png"%k).convert("RGB").resize((w,h)); ImageDraw.Draw(im).text((5,h-14),k,fill="yellow"); o.paste(im,((i%c)*w,(i//c)*h))
    o.save(O+"/"+out,quality=80)
def save_lines(h,w=.1): return [LPL+"Stats.JustSave","wait %s"%w,"call %s SaveSlotSelectionScreen.OnSlotSelection Slot5"%h,"call %s SaveSlotSelectionScreen.OnSlotConfirmed"%h,"wait 2.5"]
def plants(n):
    z("call static:Zs1 Plants %s/%s.pl"%(O,n),show=False); return set(open(O+"/%s.pl"%n).read().splitlines())
def pdiff(a,b,r=100):
    A,B=[set(open(O+"/%s.pl"%n).read().splitlines()) for n in(a,b)]; p=pos()
    def nr(s): return [l for l in s if sum((float(v)-w)**2 for v,w in zip(re.findall(r"-?[\d.]+",l.split("|")[3])[::2],(p[0],p[2])))<r*r]
    print("   plants within %d m: %d -> %d, lost %d, new %d"%(r,len(nr(A)),len(nr(B)),len(nr(A-B)),len(nr(B-A))),nr(A-B)[:4],flush=True)
def slot_back(name="start"):
    """at the title: slot 5 from a kept copy, then loads it"""
    import shutil
    e2e.to_title(t); src=Path("C:/ForestCopies/saves-backup-t68-start/0/SinglePlayer/Slot5" if name=="start" else "C:/ForestCopies/t68/slots/"+name)
    assert (src/"__RESUME__").exists(); shutil.rmtree(SAVE); shutil.copytree(src,SAVE); e2e.load_slot(t,5); dll(); cheat(); print("slot",name,pos(),flush=True)
def slot_keep(name):
    import shutil
    d=Path("C:/ForestCopies/t68/slots/"+name); d.parent.mkdir(exist_ok=True); shutil.rmtree(d,ignore_errors=True); shutil.copytree(SAVE,d)
def bag(show=True,tag=""):
    R("call static:Mt2 To %s/bag.txt Bag"%O); s=open(O+"/bag.txt").read().split(" ; "); t_=float(s[0].split()[1]); o={}
    for x in s[1:-1]:
        a=x.split("|"); o.setdefault((a[1],a[2]),[]).append((round(float(a[0][5:]),2),round(float(a[3][4:]),2),a[4],a[5]))
    if show: print("  ",tag,"t %.2f"%t_,{k:sorted(v) for k,v in o.items()},s[-1],flush=True)
    return t_,{k:sorted(v) for k,v in o.items()},s[-1]
def bagcmp(a,b,lim=.2):
    dt=b[0]-a[0]; bad=[]; w=0
    for k in sorted(set(a[1])|set(b[1])):
        x,y=a[1].get(k,[]),b[1].get(k,[])
        if len(x)!=len(y): bad.append((k,"count",len(x),len(y))); continue
        for p_,q_ in zip(x,y):
            e=q_[0]-(p_[0]-dt); e2=q_[1]-(p_[1]+dt); w=max(w,abs(e),abs(e2))
            if abs(e)>lim or abs(e2)>lim: bad.append((k,p_,q_,"left off %.2f age off %.2f"%(e,e2)))
    print("  == bag after %.2f s: worst off %.3f s, %s, %s"%(dt,w,b[2],bad or "all right"),flush=True)
def capstart(i):
    import shutil
    R("capture %s-src"%i,"waitidle 30","wait 1",timeout=60); S_=e2e.CONFIG/"savestates"; shutil.copyfile(max(S_.glob("%s-src*.fosave"%i),key=lambda q:q.stat().st_mtime),S_/"segments"/("%s.fosave"%i)); R("call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","select %s"%i)
def recm(i="zzm"):
    m=mark(); R("restart %s"%i,"waitidle 30","wait 1",timeout=60); go(246,-693,10); time.sleep(5); go(230,-693,10); time.sleep(2.5); since(m,"finished|aborted|xception|start state")
def rt(): return float(str(g(M+"._timer.Run.Recorder.Elapsed")).split()[0])
def near1(ty,part,r=40):
    for l in R("type %s %d"%(ty,r))[0].lines:
        if part in l and "#" in l: return re.search(r"#-?\d+",l).group(0)
def cmpbest(w="Best"): R("call %s %s._timer.SelectComparison %s"%(P,M,w))
def at_t(ts,names,pre=3.0):
    """jump pre s before each time, play, a shot at it"""
    for t_,n in zip(ts,names):
        seek(max(0,t_-pre)); play(); 
        e_=time.time()+pre+15
        while T()<t_ and time.time()<e_: time.sleep(.03)
        R("shot "+n); print("   ",n,"T",T(),"want",t_)
