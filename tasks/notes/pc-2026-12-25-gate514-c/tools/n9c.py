from k import *
# 3 feathers and 3 sap on the cog, an axe never upgraded, after a Full load; the counter read at once and later
god(); C='call %s '%ME; am=lambda i: str(val(rr(C+'Inventory.AmountOf %d true'%i,errors_ok=True)[0])).split()[-1]
for k in range(int(sys.argv[1])):
    rr('restore e2e-g-plain-src load','wait 3',timeout=40,errors_ok=True); god(); a=(cnts(80),am(42),am(104))
    rr(C+'Inventory.AddItem 42 3 true false null',C+'Inventory.AddItem 104 3 true false null','press Inventory','wait 1.2',C+'Inventory.RemoveItem 80 1 false false',C+'Inventory.RemoveItem 42 3 false false',C+'Inventory.RemoveItem 104 3 false false',C+COG+'.Add 80 1 null',C+COG+'.Add 42 3 null',C+COG+'.Add 104 3 null','wait 0.3',C+COG+'.DoCraft','wait 2',errors_ok=True)
    c=cnts(80); rr('wait 1.5','press Inventory','wait 1.2',errors_ok=True); eq(80); n=nums(80)
    print(k+1,'before',a,'| 2 s after',c,'| axe out',cnts(80),'damage',n['weaponDamage'],'speed',n['weaponSpeed'],'pieces',pieces().get(17),'bag',am(42),am(104),flush=True)
