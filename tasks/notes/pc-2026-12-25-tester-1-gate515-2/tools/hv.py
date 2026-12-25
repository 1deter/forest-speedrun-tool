from q import *
P=e2e.PLUGIN; R='OverlayPlugin._host._modules[practicerun].'; S='OverlayPlugin._host._modules[savestates].'; T='static:ForestOverlay.Game.EnemyKeeper '
god(); e2e.segments(ctx(),f.spot('e2e-g-axl',f.X,f.Y+.1,f.Z,more='restore  = load')+f.spot('e2e-g-lg',f.X,f.Y+.1,f.Z,more='restore  = load')); 
for a,b in(('axl','axr'),('lg','log2')): shutil.copyfile(e2e.CONFIG/'savestates'/'segments'/('e2e-g-%s.fosave'%b),e2e.CONFIG/'savestates'/'segments'/('e2e-g-%s.fosave'%a))
def see():
    for q in ('get static:UnityEngine.Time timeScale','get %s %sHoldFreezesWorld'%(P,R),'get %s %sNearViewsComing'%(P,R),'get %s %s_savestates.Busy'%(P,R),'get %s %s_savestates.Settling'%(P,R),'get %s %s_worldStill'%(P,R),'get %s %sWatchHasTheGame'%(P,R),'get %sRestoring'%T,'get %sMembersPlaced'%T,'get %sClearing'%T,'get static:Cheats NoEnemies','call static:ForestOverlay.Game.MenuClose PauseMenuOpen'):
        b=rr(q,errors_ok=True)[0]; print('  ',q.split(' ',2)[-1][-46:],'=',b.error or b.lines[-1:])
for sid in ('e2e-g-axl','e2e-g-lg'):
    rs('e2e-g-ax3',2); rr('restart '+sid,'wait 7',timeout=60,errors_ok=True); print(sid,'holding',f.holding(g)); see()
    rr('axis Vertical 1 0.2','wait .4','release all',errors_ok=True)
# the same with enemies on
rr('set static:Cheats NoEnemies false'); rr('restart e2e-g-axl','wait 7',timeout=60,errors_ok=True); print('enemies on: holding',f.holding(g)); see(); god()
