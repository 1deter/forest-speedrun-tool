"""rp.py: bridge lines from stdin; W <run> <spot> = watch, S = state, SEEK t; prints short replies"""
import sys,re,b
P="RD"+(sys.argv[1] if len(sys.argv)>1 else "20"); M="BepInEx_Manager OverlayPlugin._host._modules"
o=[]
for l in sys.stdin.read().splitlines():
    w=l.split()
    if not w: continue
    if w[0]=="W": l="call static:%sRep Watch C:/ForestCopies/t9/runs/%s.run %s"%(P,w[1],w[2])
    elif w[0]=="S": l="call static:%sRep State"%P
    elif w[0]=="SEEK": l="call static:%sRep Seek %s"%(P,w[1])
    elif w[0]=="STOP": l="call static:%sRep Stop"%P
    o.append(l.replace("M[",M+"["))
for c,r in b.run("\n".join(o),110):
    r=[x for x in r if not x.startswith("ok (") and "__done" not in x and "screenshot ->" not in x]
    if c.startswith(("wait","echo","shot")) and not r: continue
    print(c.split("Rep ")[-1].replace(M,"M")[:60],"=>"," / ".join(r)[:420].replace('State() returned ',''))
