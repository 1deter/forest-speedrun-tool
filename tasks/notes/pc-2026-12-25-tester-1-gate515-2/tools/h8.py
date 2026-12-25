# step 8: Logs in the inventory on, 3 stored
from q import *
P=e2e.PLUGIN; CF='OverlayPlugin._host._modules[inventorytools]._logsCfg.Value'; w=sys.argv[1]; god()
def see(n): st(n); print('   stored',val(rr('call static:ForestOverlay.Game.LogStore Stored')[0]),'on',val(rr('get %s %s'%(P,CF),errors_ok=True)[0]))
if w=='make':
    rs('e2e-g-ax3',2); go_flat(); rr('set %s %s true'%(P,CF),'wait 1',errors_ok=True); see('h8-on')
    for i in range(3): rr('call %s Inventory.Logs.Lift'%ME,'wait 0.6',errors_ok=True)
    see('h8-three'); mkspot('e2e-g-st3'); rr('wait 1')
    for i in range(3): rr('call %s Inventory.Logs.RemoveLog false'%ME,errors_ok=True)
    see('h8-gone')
    L=Log2(); rs('e2e-g-st3',5); see('h8-restart'); held(L); L=Log2(); full('e2e-g-st3'); see('h8-full'); held(L)
    rs('e2e-g-log2',4); see('h8-log2-on')
else:
    e2e.to_title(ctx()); L=Log2(); full('e2e-g-st3'); rr('wait 2'); see('h8-title'); held(L); rr('set %s %s false'%(P,CF),'wait 1'); see('h8-off')
