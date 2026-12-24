"""control for the drag: the same stand and save, no replay"""
import sys; W=sys.argv[1]
from z import *
if W=="a":
    slot_back(); R("go zze","wait 3","select zze","tab close"); snap("k0"); time.sleep(14); snap("k1"); diff("k0","k1"); t1=time.time(); R(*save_lines(slot())); saved(t1)
else:
    load(); R("go zze","wait 3"); snap("k2"); diff("k0","k2")
    A,B,K=rd("d0"),rd("d2"),rd("k2"); print("drag's 4 zones:",[(k,A[k][2].count("FF"),"drag",B[k][2].count("FF"),"control",K[k][2].count("FF")) for k in ("0/815","0/965","0/1059","0/1520")])
