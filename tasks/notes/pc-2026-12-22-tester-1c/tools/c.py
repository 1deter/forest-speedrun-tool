"""c.py x y name [x0 y0 x1 y1 in 1300-px units] : click + shot"""
from h import *
a=sys.argv
if a[1]!="-": cl(float(a[1]),float(a[2]))
time.sleep(.5)
c=tuple(int(float(v)/K) for v in a[4:8]) if len(a)>4 else None
S(a[3],c,w=800 if c else 1100)
