from lab import *
tag=sys.argv[1]
def st(n):
    v=[val(x) for x in many(['get %s %s'%(ME,p) for p in ('Inventory.Logs._logs','Inventory.Logs._logsHeld[0].activeSelf','Inventory.Logs._logsHeld[1].activeSelf','Inventory._equipmentSlots[0]._itemId','Inventory._itemViews[64]._held.activeInHierarchy')]+['call %s Animator.GetBool logHeld'%ME])]
    print(n,'logs %s, shown %s %s, right hand %s, axe shown %s, animator logHeld %s'%tuple(v)); shot(tag+'-'+n)
run('set static:Cheats GodMode true','call %s %s.Reload'%(e2e.PLUGIN,g.mod('practice')))
st('now')
rr('restart e2e-g-suit','wait 3',errors_ok=True); go_flat(); logs(0); eq(80); st('dropped')
rr('restart e2e-g-ax3','wait 3',errors_ok=True); go_flat(); st('clean')
if watch('e2e-g-suit'): leave()
st('replay')
rr('restart e2e-g-suit','wait 3',errors_ok=True); go_flat(); logs(0); eq(80); rr('restart e2e-g-ax3','wait 3',errors_ok=True); go_flat()
rr('restart e2e-g-suit','wait 3',errors_ok=True); rr('restart e2e-g-ax3','wait 3',errors_ok=True); st('quick')
