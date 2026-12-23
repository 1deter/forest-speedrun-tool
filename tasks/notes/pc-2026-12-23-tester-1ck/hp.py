"""hp.py: HUD profile files (T-1620). show | line <profile> <true|false|none> | cfg <true|false> | log"""
import os,re,sys,shutil
B=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx"; H=B+r"\config\ForestOverlay\hud"; K="@HUD.ShowRunTimer"
import cfg
def line(n):
    p=H+"\\"+n+".txt"; m=re.search(r"(?m)^%s = ?([^\r\n]*)"%re.escape(K),open(p,"rb").read().decode("utf-8-sig")) if os.path.exists(p) else None
    return m.group(1) if m else ("no line" if os.path.exists(p) else "no file")
def put(n,v):
    p=H+"\\"+n+".txt"; b=open(p,"rb").read(); b2=re.sub(rb"(?m)^@HUD\.ShowRunTimer = ?[^\r\n]*\r?\n",b"",b)
    if v!="none": b2=b2.replace(b"\n@",b"\n@HUD.ShowRunTimer = "+v.encode()+b"\r\n@",1)
    open(p,"wb").write(b2)
def show():
    print("files",{f[:-4]:line(f[:-4]) for f in sorted(os.listdir(H)) if f.endswith(".txt")}); cfg.show("HUD","ShowRunTimer")
def log():
    for l in open(B+r"\LogOutput.log",encoding="utf-8",errors="replace"):
        if re.search(r"HUD profile|ForestOverlay v|\[Error|xception",l): print(l.strip()[:230])
if __name__=="__main__":
    a=sys.argv[1:]
    if a[0]=="line": put(*a[1:])
    if a[0]=="cfg": cfg.put("HUD","ShowRunTimer",a[1])
    if a[0]=="log": log()
    show()
