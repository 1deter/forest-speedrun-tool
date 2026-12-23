"""k.py: bridge lines from stdin, RD = the newest probe number in n.txt; prints only calls/gets/errors, short"""
import sys,b
n=open("n.txt").read().strip(); T=sys.stdin.read().replace("~","call static:RD"+n)
W=int(sys.argv[1]) if len(sys.argv)>1 else 1500
for c,r in b.run(T,100):
    t=" / ".join(x for x in r if "__done" not in x)
    if c.startswith(("call","get","status","player","spots","log","type","find","inspect","fields")) or "rror" in t: print(c.split(":RD"+n)[-1][:60],"|",t.split("returned ")[-1][:W])
