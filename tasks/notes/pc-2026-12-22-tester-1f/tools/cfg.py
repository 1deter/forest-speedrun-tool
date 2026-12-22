"""cfg.py get|set Section Key [value] on the plugin config; secrets only as empty/set"""
import re,sys
p=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\com.deter.forestoverlay.cfg"
def rd(): return open(p,"rb").read().decode("utf-8")
def find(b,sec,k):
    i=b.index("[%s]"%sec); j=b.find("\n[",i+1); j=len(b) if j<0 else j
    m=re.search(r"(?m)^%s = ?([^\r\n]*)"%re.escape(k),b[i:j]); return (m and (i+m.start(1),i+m.end(1)))
def show(sec,k):
    b=rd(); s=find(b,sec,k) if "[%s]"%sec in b else None; v=None if not s else b[s[0]:s[1]]
    if v is not None and re.search("token|key",k,re.I) and k!="TokenSite": v="set" if v else "empty"
    print(sec,k,"=",v)
def put(sec,k,v):
    b=rd(); s=find(b,sec,k)
    if not s: raise SystemExit("no key %s.%s"%(sec,k))
    n=(b[:s[0]]+v+b[s[1]:]).encode("utf-8"); open(p,"wb").write(n); show(sec,k)
if __name__=="__main__":
    if sys.argv[1]=="get":
        for a in sys.argv[2:]: show(*a.split("."))
    else:
        for a in sys.argv[2:]:
            q,v=a.split("=",1); put(*q.split("."),v)
