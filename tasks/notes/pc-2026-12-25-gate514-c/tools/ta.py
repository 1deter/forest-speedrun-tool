from k import *
T,sid=sys.argv[1:3]; q=lambda n:print(n,list(nums(80).values()),cnts(80),pieces().get(17),flush=True)
C='call %s '%ME; am=lambda i: str(val(rr(C+'Inventory.AmountOf %d true'%i,errors_ok=True)[0])).split()[-1]
god(); rs(sid,3); q('before'); a=(am(42),am(104))
rr('press Inventory','wait 1.5',C+'Inventory.RemoveItem 80 1 false false',C+COG+'.Add 80 1 null','wait 0.5',errors_ok=True); shot(T+'-0'); print('on cog',cnts(80))
real('key',0.2,'2e','1.2'); rr('wait 1',errors_ok=True); print('after the real key C',cnts(80))
if cnts(80)!='none' and str(cnts(80))!="['0']":
    b=rr('type UpgradeCleaner all',errors_ok=True)[0]; h=re.findall(r'(#-?\d+)',' '.join(b.lines)); print('cleaners',len(h))
    for x in h:
        v=val(rr('get %s GameObject.activeInHierarchy'%x,errors_ok=True)[0])
        if v=='True': r=rr('call %s UpgradeCleaner.CheckDisassemble'%x,'wait 1.5',errors_ok=True); print('CheckDisassemble',x,r[0].error or r[0].lines[-1:])
    print('now',cnts(80))
shot(T+'-1'); rr('press Inventory','wait 1.5',errors_ok=True); view(); eq(80); q('taken apart'); print('feathers, sap',a,'->',(am(42),am(104))); shot(T+'-2')
for i in range(2): rs(sid,3); q('RESTART %d'%(i+1))
shot(T+'-3'); sheet(T,*[T+'-%d'%i for i in range(4)])
