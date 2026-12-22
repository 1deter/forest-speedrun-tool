"""cfgset.py site|dead: game closed. Points the copy's config at the local site with its own runner, or back. TokenSite is another address on purpose: the kept-runner file outside the game stays untouched. Prints key names only."""
import sys,re,site5
F=r"C:\ForestCopies\3\BepInEx\config\com.deter.forestoverlay.cfg"
def put(t,sec,key,val):
    m=re.search(r"(?ms)^\[%s\]\s*\n(.*?)(?=^\[|\Z)"%re.escape(sec),t)
    if not m: return t.rstrip()+"\n\n[%s]\n%s = %s\n"%(sec,key,val)
    b=m.group(1); n,c=re.subn(r"(?m)^%s =.*$"%key,lambda _:"%s = %s"%(key,val),b)
    if not c: n="%s = %s\n"%(key,val)+b
    return t[:m.start(1)]+n+t[m.end(1):]
t=open(F,encoding="utf-8-sig").read()
if sys.argv[1]=="site": v=[("Site","Url",site5.B),("Site","Token",site5.tok("runner")),("Site","TokenSite","http://127.0.0.1:1"),("Runs","LocalRunnerId",site5.tok("rid"))]
else: v=[("Site","Url","http://127.0.0.1:1"),("Site","Token",""),("Site","TokenSite","")]
for a in v: t=put(t,*a)
open(F,"w",encoding="utf-8").write(t); print("set",[a[1] for a in v])
for k in ("Url","Token","TokenSite"):
    m=re.search(r"(?m)^%s = ?(.*)$"%k,t); print(k,"=",(m.group(1) if k!="Token" else ("set" if m.group(1).strip() else "empty")) if m else "absent")
