from lab import *
run('set static:Cheats GodMode true','set static:Cheats NoEnemies true','call %s %s.Reload'%(e2e.PLUGIN,g.mod('practice')))
rr('restart e2e-g-ax3','wait 3',errors_ok=True); go_flat(); a=snap(); h0=sha(); print('slot',h0); shot('s9-own')
def st(): return [val(x) for x in many(['get %s Inventory.CurrentView'%ME,'get %s %s._camOn'%(e2e.PLUGIN,RUN),'get static:TheForest.Utils.Scene HudGui.SaveSlotSelectionScreen.activeSelf','get static:UnityEngine.Time realtimeSinceStartup'])]
for how in ('switch','esc','late'):
    L=Log2(); print('==',how)
    if not watch('e2e-g-suit'): print('no replay'); break
    rr(SAVE,'wait 0.3',errors_ok=True); print('in replay, save asked',st()); shot('s9-in-'+how)
    if how=='esc':
        p=real('key','0.2','01','0.08',bg=True)
        b=rr(*(['wait 0.1',SAVE]*22),errors_ok=True); p.wait()
    elif how=='late':
        rr('call %s %s.ToggleReplayCamera'%(e2e.PLUGIN,RUN),'wait 1.0',SAVE,'wait 0.2',errors_ok=True); print('1.0 s after leaving',st())
        rr('wait 0.3',SAVE,'wait 0.2',errors_ok=True); print('1.5 s',st())
    else:
        rr('call %s %s.ToggleReplayCamera'%(e2e.PLUGIN,RUN),SAVE,'wait 0.1',SAVE,'wait 0.1',SAVE,'wait 0.1',SAVE,'wait 0.2',errors_ok=True)
    print('after leaving',st()); shot('s9-out-'+how); rr('wait 2',errors_ok=True); print(st()); h=sha(); print('slot same',h==h0, '' if h==h0 else h)
    own_lines(L)
    if st()[2]=='True': shot('s9-screen'); break
json.dump(a,open('own9.json','w')); print('DIFF','\n '.join(['']+diff(a,snap())))
