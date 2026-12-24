from h import *
import h as _h, json
CLM="BepInEx_Manager OverlayPlugin._host._modules[commandline]"
SC.update({";":"27","'":"28","=":"0D","/":"35"}); SH_={'"':"28","%":"06","+":"0D","(":"0A",")":"0B",":":"27"}
def typ(s):
    for c in s:
        lo=c.lower()
        if c in SH_ or c!=lo: dn("2A"); k=SH_.get(c) or SC[lo]; dn(k); time.sleep(.02); up(k); up("2A")
        else: dn(SC[c]); time.sleep(.02); up(SC[c])
        time.sleep(.025)
    time.sleep(.1)
N=[]
def sh(n,wait=.05): S(n,w=960,wait=wait); N.append(n)
def ty(line,n=None):
    if G(CLM+".PanelOpen")!="True": key("35"); time.sleep(.2)
    typ(line)
    if n: sh(n)
def cmd(line,n=None,twice=False,after=.4,mid=None):
    ty(line,mid); key(ENT); time.sleep(.15)
    if twice: time.sleep(.2); key(ENT)
    time.sleep(after)
    if n: sh(n)
def esc(k=1):
    for _ in range(k): key(ESC); time.sleep(.2)
def pos(): return os.path.getsize(q.LOG)
def said(p,pat=r"ommand line: (ran|not)|xception|eb spots|ebsite spots"):
    R(["wait 2.1"]); print("\n".join("   "+l for l in log(p,pat)))
def sheet(out,ns=None,c=3,w=640):
    ns=ns or N; ims=[Image.open(os.path.join(SH,n+".jpg")) for n in ns]; hh=w*9//16; o=Image.new("RGB",(c*w,-(-len(ns)//c)*hh))
    for i,m in enumerate(ims): o.paste(m.resize((w,hh)),(i%c*w,i//c*hh))
    o.save(os.path.join(SH,out+".jpg"),quality=82); N[:]=[]
def spots(f="Type"): return [l for l in R(["spots "+f]).splitlines() if "'" in l]
