from k import *
from n5 import full
god(); T=sys.argv[1]
rs('e2e-g-ax3',2.5); L=Log2(); full('e2e-g-log2'); st(T+'-5-again'); rr('wait 5'); st(T+'-5-later',False)
for x in L.since(r"Savestate|LoadStep|held at|\blogs?\b|xception|Lift"):
    if 'Bridge #' not in x: print('  LOG',x[:600])
