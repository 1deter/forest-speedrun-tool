from k import *
god(); n,a,w=sys.argv[1:4]
if a=='own2':
    rs('e2e-g-suit',3); go_flat(); rr('call %s Inventory.Equip 143 false'%ME,'set %s Stats.BatteryCharge 61'%ME,'wait 1.5',errors_ok=True)
else: rs(a,3); go_flat()
if a=='e2e-g-own1': eq(88)
round_trip(n,w,esc=True); st(n+'-end',False)
