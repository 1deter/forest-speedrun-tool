from k import *
sid=sys.argv[1]; q=lambda n:print(n,list(nums(80).values()),cnts(80),pieces().get(17),flush=True)
if val(rr('get %s Inventory.CurrentView'%ME)[0])=='Inventory': rr('press Inventory','wait 1.5',errors_ok=True)
view(); shot(sid+'-0'); eq(80); q('taken out'); shot(sid+'-1'); mkspot(sid); L=Log2()
for i in range(5): rs(sid,3); q('Q%d'%(i+1))
own_lines(L,r'numbers without|pieces? of before|xception'); shot(sid+'-2'); sheet(sid,sid+'-0',sid+'-1',sid+'-2')
