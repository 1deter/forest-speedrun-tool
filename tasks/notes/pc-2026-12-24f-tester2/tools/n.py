"""n.py helpers: go(lines) prints, pic(names) -> t57 jpgs"""
import lib; from lib import *
from PIL import Image
D=Path("C:/ForestCopies/t57")
def go(*l,q=False,timeout=60,w=400):
    r=G.run(*l,errors_ok=True,timeout=timeout)
    if not q:
        for b in r:
            s="\n".join(b.lines or [])[:w]
            if s or b.error: print(">",b.cmd[:90],"|",s,b.error or "",flush=True)
    return r
def pic(*names,cols=2,w=960,out="look"):
    shots(D,names); im=[Image.open(D/(n+".png")).convert("RGB") for n in names]
    h=int(w*im[0].height/im[0].width); rows=(len(im)+cols-1)//cols
    o=Image.new("RGB",(w*min(cols,len(im)),h*rows))
    for i,m in enumerate(im): o.paste(m.resize((w,h),Image.LANCZOS),((i%cols)*w,(i//cols)*h))
    o.save(D/(out+".jpg"),quality=85)
def launch():
    print(str(G.call("game",{"action":"launch"}))[-200:])
    for _ in range(90):
        try:
            if G.run("wait .1",errors_ok=True): break
        except Exception: pass
        time.sleep(2)
    time.sleep(4)
def close(): print(str(G.call("game",{"action":"close"}))[-160:])
LOG=Path("C:/ForestCopies/2/BepInEx/LogOutput.log")
def errs():
    for l in LOG.read_text(encoding="utf-8",errors="replace").splitlines():
        if re.search(r"xception|\[Error|not found",l): print("LOG",l[:220])
W=P+" OverlayPlugin._host._modules[mainwindow]"; CL=P+" OverlayPlugin._host._modules[commandline]"
f2="call %s.F2Pressed"%W
def typ(s,enter=True,shot=None,stay=False,open_=True,pre=()):
    """a line typed into the / menu, optionally pictured before Enter"""
    L=[*pre]
    if open_: L+=["call %s.Toggle"%CL,"wait .4"]
    L+=['call %s._s.Type "%s"'%(CL,s),"wait .4"]
    if shot: L+=["shot "+shot,"wait .2"]
    if enter: L+=["call %s.Enter %s"%(CL,"true" if stay else "false"),"wait .6"]
    else: L+=["call %s.Toggle"%CL,"wait .3"]
    return L
def rows(line,info=True):
    G.run("call %s.Toggle"%CL,"wait .2",'call %s._s.Type "%s"'%(CL,line),"wait .2",errors_ok=True)
    n=int(str(e2e.parse_value(G.run("get %s._s.Rows.Count"%CL,errors_ok=True)[0].lines[0])))
    g=lambda f:[(b.lines or ["= ?"])[0].split(" = ",1)[-1].strip().strip('"') for b in G.run(*["get %s._s.Rows[%d].%s"%(CL,i,f) for i in range(n)],errors_ok=True)] if n else []
    a=list(zip(g("Label"),g("Info"))); G.run("call %s.Toggle"%CL,"wait .2",errors_ok=True); return a
def notes(since): return [l.split("] ",1)[-1][:170] for l in t.log.since(since).splitlines() if re.search("Command line|xception|Settings: |Attempt|attempt|Free timer|free timer|Notice",l) and "Bridge #" not in l]
sys.path.insert(0,str(lib.R)+"/scripts"); import sendinput as si, contextlib, io
SC=dict(esc="01",f2="3c",f5="3f",slash="35",enter="1c",down="50",up="48",tab="0f")
def real(*a):
    f=io.StringIO()
    with contextlib.redirect_stdout(f): rc=si.main(list(map(str,a)))
    if rc or "could not" in f.getvalue(): print("   real",a,f.getvalue().strip()[-150:],flush=True)
def k(name,wait=.7): real("key",0,SC[name],.06,1,.05); time.sleep(wait)
def click(x,y,wait=.6): real("click",0,x,y); time.sleep(wait)
