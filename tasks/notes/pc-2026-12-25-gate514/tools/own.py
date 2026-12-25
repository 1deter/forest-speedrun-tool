from lab import *
S=lambda: {k:v for k,v in zip(('logs','r','l','chest','feet','full','view','state'),[val(x) for x in many(['get %s %s'%(ME,p) for p in ['Inventory.Logs._logs']+['Inventory._equipmentSlots[%d]._itemId'%i for i in range(5)]+['Inventory.CurrentView','ScriptSetup.pmControl.ActiveStateName']])])}
run('set static:Cheats GodMode true','set static:Cheats NoEnemies true')
run('call %s %s.Reload'%(e2e.PLUGIN,g.mod('practice')))
for k in range(int(sys.argv[1])):
    rr('restart e2e-g-ax3','wait 3',errors_ok=True); go_flat(); a=snap(); A=S(); shot('own%d-a'%k)
    L=Log2()
    if watch('e2e-g-suit'): time.sleep(1); print('in replay',S()); leave()
    print('before',A); print('after 4 s',S()); shot('own%d-b'%k); b=snap(); print('DIFF','\n  '.join(['']+diff(a,b)))
    print('\n'.join(x[:300] for x in L.since(r'(?i)\blogs? (not|set|back|carried|put)|own game (is|not)|xception') if 'Bridge #' not in x))
