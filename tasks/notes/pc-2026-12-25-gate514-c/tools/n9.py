from k import *
T=sys.argv[1]; god(); C='call %s '%ME
def go(k,n=3):
    rs('e2e-g-plain',2.5); go_flat()
    am=lambda i: str(val(rr(C+'Inventory.AmountOf %d true'%i,errors_ok=True)[0])).split()[-1]
    b=rr(C+'Inventory.AddItem 42 %d true false null'%n,C+'Inventory.AddItem 104 %d true false null'%n,'wait 0.5','press Inventory','wait 1.5',errors_ok=True); print(k,'bag before: feathers',am(42),'sap',am(104),'axe',cnts(80))
    b=rr(C+'Inventory.RemoveItem 80 1 false false',C+'Inventory.RemoveItem 42 %d false false'%n,C+'Inventory.RemoveItem 104 %d false false'%n,C+COG+'.Add 80 1 null',C+COG+'.Add 42 %d null'%n,C+COG+'.Add 104 %d null'%n,'wait 0.3',
      'get %s %s._validRecipe._name'%(ME,COG),'get %s %s._ingredients'%(ME,COG),errors_ok=True)
    print('  Add answers',[ (x.error or x.lines[-1])[-40:] for x in b[3:6]],'recipe',val(b[7]),'on the cog',' '.join(b[8].lines)[-260:])
    ing=many(['get %s %s._ingredients.Count'%(ME,COG)]); print('  ingredients',val(ing[0])); shot(T+'-9-cog%s'%k)
    rr(C+COG+'.DoCraft',errors_ok=True); o=[]
    for i in range(12):
        o.append((round(i*.5,1),cnts(80),val(rr('get %s %s._upgradeCog.enabled'%(ME,COG),errors_ok=True)[0]))); rr('wait 0.35',errors_ok=True)
    print('  counter after DoCraft',[x for i,x in enumerate(o) if i==0 or x[1:]!=o[i-1][1:]]); print('  left on cog',am(42),am(104)); shot(T+'-9-done%s'%k)
    rr('press Inventory','wait 1.5',errors_ok=True); eq(80); print('  out: counter',cnts(80),'pieces',pieces(),'feathers in bag',am(42),'numbers',list(nums(80).values())); st(T+'-9-held%s'%k)
for k in sys.argv[2:]: go(k)
sheet(T+'-9',*[T+'-9-%s%s'%(x,sys.argv[2]) for x in('cog','done','held')])
