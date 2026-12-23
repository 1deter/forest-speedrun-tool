"""dif.py a b: lines of b whose path is not in a"""
import sys
from lib import rows,strip
def k(l):
    p=l.split("\t"); return p[1] if len(p)>2 else " ".join(strip(l).split()[:2])
from collections import Counter
a=Counter(k(l) for l in rows(sys.argv[1]))
for l in rows(sys.argv[2]):
    if a[k(l)]>0: a[k(l)]-=1; continue
    print(strip(l).replace("HudGui/HUD_Ngui/Camera_HUD","~")[:620])
