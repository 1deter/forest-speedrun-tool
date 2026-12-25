# T-2514 step 2: an axe in the hand before the swim; then both logs dropped; and step 5
from q import *
god()
for how in ('land','swim'):
    rs('e2e-g-ax3',2); go_flat(); eq(80); st('h2-%s-axe'%how,False)
    if how=='swim': swim()
    L=Log2(); rs('e2e-g-log2',5); st('h2-%s-logs'%how); held(L)
    logs(0); rr('wait 3'); st('h2-%s-dropped'%how); print('  ground',len(ground()))
rs('e2e-g-log2',3); st('h5-own',False); L=Log2(); full('e2e-g-axr'); st('h5-axr'); held(L); print('  ground',len(ground()))
sheet('h2','h2-land-logs','h2-land-dropped','h2-swim-logs','h2-swim-dropped','h5-axr',w=640)
