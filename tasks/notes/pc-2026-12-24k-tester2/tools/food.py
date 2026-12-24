import sys; sys.argv=["x"]
from c1 import *
dll(); ID="e2e-seamE"
for k in range(2):
    R_("tab close","select "+ID,"restart "+ID,"wait .3",timeout=60); a=st("food%d"%k); print([(q[:40],v) for q,v in a.items() if q.startswith(("fire","food"))]); time.sleep(5)
    a=st("foodb%d"%k); print([(q[:40],v) for q,v in a.items() if q.startswith(("fire","food"))])
