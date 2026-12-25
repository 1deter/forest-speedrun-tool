from k import *
how=sys.argv[1]
if val(rr('get %s Inventory.CurrentView'%ME)[0])=='PlaneCrash': rr('press Jump 3','wait 9',errors_ok=True)
view(); god(); print(e2e.fmt(g.pos()),'axe owned',rr('call %s Inventory.AmountOf 80 true'%ME,errors_ok=True)[0].lines[-1:]); shot('ng-%s-0'%how)
q=lambda n:print(n,list(nums(80).values()),cnts(80),pieces().get(17),flush=True)
if how=='held': rr('call %s Inventory.AddItem 80 1 true false null'%ME,'wait .5',errors_ok=True); print('held first',eq(80)); q('plain, held')
craft(80,42,3); q('crafted (not taken out yet)'); print(eq(80)); q('taken out'); shot('ng-%s-1'%how)
