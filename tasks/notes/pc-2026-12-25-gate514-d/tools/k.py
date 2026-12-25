from lab import *
def st(n,pic=True):
    v=[val(x) for x in many(['get %s %s'%(ME,p) for p in ('Inventory.Logs._logs','Inventory.Logs._logsHeld[0].activeSelf','Inventory.Logs._logsHeld[1].activeSelf','Inventory._equipmentSlots[0]._itemId','Inventory._itemViews[64]._held.activeInHierarchy','Inventory._equipmentSlots[1]._itemId')]+['call %s Animator.GetBool logHeld'%ME])]
    print('%-22s logs %s, shown %s %s, right %s, axe shown %s, left %s, logHeld %s'%tuple([n]+v),flush=True)
    if pic: shot(n)
    return v
def god(): rr('set static:Cheats GodMode true','set static:Cheats NoEnemies true',errors_ok=True)
def rs(sid,w=4):
    b=rr('restart '+sid,'wait %s'%w,errors_ok=True)
    if b[0].error: raise SystemExit('restart failed: %s'%b[0].error)
LP=r'LoadStep|carried before|own game is|xception|logs? \d|hands put back|START STATE|not restored'
def view(): print('view',val(rr('get %s Inventory.CurrentView'%ME)[0]))
