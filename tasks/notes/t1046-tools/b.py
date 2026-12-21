import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import quick as q
if __name__=="__main__":
    ls=sys.argv[1:]
    if ls and ls[0]=="-f": ls=[l.rstrip("\n") for l in open(ls[1],encoding="utf-8") if l.strip()]
    print("\n".join(l for l in q.bridge(ls,240).splitlines() if not l.startswith("< #") or "error" in l))
