"""fs.py <file>: the far log, each different state once, with steps and long frames"""
import sys,re
last=None
for l in open(sys.argv[1]):
    t,r=l.strip().split(" ",1)
    if r.startswith(("STEP","FRAME")): print(t,r); continue
    r=r.replace(" toggles 0/0","")
    if r!=last: print(t,r)
    last=r
