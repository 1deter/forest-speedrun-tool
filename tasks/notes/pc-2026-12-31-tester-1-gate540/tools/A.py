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
