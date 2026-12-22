"""l2.py <tag> <delay...>: weight of the full-body layer after a bomb and a restart, 8 s on"""
from tl import *
W="call %s Animator.GetLayerWeight 2"%LP
for d in sys.argv[2:]:
    n="l2-%s-%s"%(sys.argv[1],d.replace(".",""))
    t=q.bridge(["restart "+s,"wait 1.2",W]+BOMB+["wait "+d,"call "+PR+" "+s,"wait 0.5",W,"shot "+n+"a","wait 2",W,"wait 3",W,"shot "+n+"b","wait 0.2","anim","axis Vertical 1 0.4","wait 0.3",W,"wait 1",W,"press Fire1 5","wait 0.25","shot "+n+"c","wait 2.5",W])
    print(d,re.findall(r"GetLayerWeight[^\n]*?(-?[\d.]+)(?:  \(|\n)",t), [l[:170] for l in t.splitlines() if "fullBody" in l][:2])
