import re
import sys,struct,json,shutil
sys.path.insert(0,"scripts"); import unity_prefs as u
o=r.shared("41_game_options"); O="static:ForestOverlay.Game.OptionMenus"; PP="static:PlayerPreferences"
def last(q): return "ERR "+str(q.error) if q.error else (q.lines or [""])[-1].split(" = ")[-1].strip()[:200]
def prefs(): return [last(q) for q in g.run(*["get %s %s"%(PP,n) for n in ("MouseSensitivityX","MouseSensitivityY","MouseSmoothing")],errors_ok=True)]
def reg():
    d={}
    with u.Key("Software\\SKS\\TheForest") as k:
        for n in k.names():
            if "MouseSens" in n or "Smoothing" in n: d[n.split("_h")[0]]=round(struct.unpack("<d",k.read(n)[1])[0],6)
    return d
def cfg():
    m=re.search(r"(?m)^SeparateMouseXY\s*=.*$",e2e.CFG.read_text(encoding="utf-8-sig")); return m.group(0) if m else "missing"
def state(what): show(what,"| game X,Y,smooth",prefs(),"| registry",reg(),"|",cfg(),"| tick",o.of(r,"_separateXY.Value"),"joined",o.of(r,"_sensJoined"),"shown",o.of(r,"_sensShown"))
def rows():
    n=o.root(r)+o.ROOM+"ControlSettings/"
    q=["Panel - Input/Option - "+x for x in ("Invert Mouse","Mouse X Sensitivity","Mouse Y Sensitivity","Mouse SMOOTHING","Xinput")]+["Panel - Devices"]
    for x in q: show("  ",x,"on",o.seen(r,n+x),"at",last(g.run('get "%s" Transform.localPosition'%(n+x),errors_ok=True)[0]))
def said(m,pat="OptionMenus|\\[Warning|\\[Error|Exception"): show("LOG",*["\n   "+l[:260] for l in r.said(m).splitlines() if re.search(pat,l)])
import subprocess
from PIL import Image
SC=dict(zip("1234567890",["02","03","04","05","06","07","08","09","0a","0b"])); SC.update({".":"34","a":"1e","b":"30","c":"2e","ENTER":"1c","BACK":"0e","ESC":"01"})
def si(*a):
    q=subprocess.run([sys.executable,"scripts/sendinput.py",*map(str,a)],capture_output=True,text=True)
    if q.returncode: show("SENDINPUT",(q.stdout+q.stderr)[-200:])
def clk(x,y,w=.7): si("click",.1,x,y,"left",.08); time.sleep(w)
def typ(t):
    for ch in ([t] if t in SC else t): si("key",.05,SC[ch],.05); time.sleep(.12)
def text(): return "dpi "+o.of(r,"_dpiText")+" unit "+o.of(r,"_unit.Value")+" DpiCfg "+o.of(r,"_dpi.Value")
def cap(n,box=(80,460,760,930)):
    r.shot(n); time.sleep(.3); p=r.folder/(n+".png"); Image.open(p).convert("RGB").crop(box).save("C:/ForestCopies/t145/out/c-%s.png"%n); return p
def exact(): return [last(q) for q in g.run("get %s MouseSensitivityX"%PP,"get %s MouseSensitivityY"%PP)],{k:v for k,v in reg().items()}
def sheet(out,*n):
    ims=[Image.open("C:/ForestCopies/t145/out/c-%s.png"%i) for i in n]; c=min(3,len(ims)); w=max(i.width for i in ims)+6; h=max(i.height for i in ims)+6
    s=Image.new("RGB",(w*c,h*((len(ims)+c-1)//c)),(200,0,200))
    for i,m in enumerate(ims): s.paste(m,(i%c*w,i//c*h))
    s.save("C:/ForestCopies/t145/out/%s.jpg"%out,quality=85)
