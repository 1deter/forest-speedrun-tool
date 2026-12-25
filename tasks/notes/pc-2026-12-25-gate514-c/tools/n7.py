from k import *
god(); CFG='OverlayPlugin._host._modules[inventorytools]._logsCfg.Value'; L=Log2()
S7=lambda n:(st(n),print('   stored',val(rr('call static:ForestOverlay.Game.LogStore Stored',errors_ok=True)[0])))
try:
    rs('e2e-g-ax3',2.5); go_flat(); rr('set %s %s true'%(e2e.PLUGIN,CFG),'wait 1',errors_ok=True)
    rr(*['call %s Inventory.Logs.Lift'%ME,'wait 0.6']*3,errors_ok=True); S7('c-7-three'); mkspot('e2e-g-lb3')
    rr('call %s Inventory.RemoveItem 78 1 false false'%ME,'wait 1',errors_ok=True); S7('c-7-two'); mkspot('e2e-g-lb2')
    for n,s in (('to3','e2e-g-lb3'),('to2','e2e-g-lb2'),('back3','e2e-g-lb3')): rs(s,4); S7('c-7-'+n)
finally:
    rs('e2e-g-ax3',2.5); rr('set %s %s false'%(e2e.PLUGIN,CFG),'wait 1',errors_ok=True); st('c-7-off',False)
own_lines(L,r'carried before|xception|not restored|stored|LogStore')
sheet('c-7','c-7-three','c-7-to2','c-7-back3','c-7-to3')
