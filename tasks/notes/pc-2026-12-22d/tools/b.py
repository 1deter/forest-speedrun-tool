"""b.py [file]: bridge lines from stdin; 'get T p1 p2 ..' is split into one get per path; prints compact."""
import sys,os
os.environ["QGAME"]="2"; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import quick
def run(text,timeout=120):
    L=[]
    for l in text.splitlines():
        l=l.strip()
        if not l or l[0]=="#": continue
        w=l.split()
        if w[0]=="get" and len(w)>3: L+=["get %s %s"%(w[1],p) for p in w[2:]]
        else: L.append(l)
    return quick.blocks(quick.bridge(L,timeout))
def show(bl):
    for c,r in bl:
        r=[x for x in r if not x.startswith("ok (")] or ["ERROR (no reply line)"]*(not c.startswith(("wait","echo")))
        if c.startswith("get ") and len(r)==1: print("  "+r[0])
        elif c.startswith("echo __done"): pass
        else: print("> "+c+("" if not r else "  | "+" / ".join(r)[:1500]))
if __name__=="__main__": show(run(sys.stdin.read()))
