from lab import *
run('set static:Cheats NoEnemies true','call static:TheForest.Utils.LocalPlayer Stats.Hit 5 false Physical','get %s Stats.Health'%ME)
def hp(): return [val(x) for x in many(['get %s Stats.Health'%ME,'get %s Stats.HealthTarget'%ME,'get %s Stats.CurrentArmorHP'%ME,'get static:Cheats GodMode','get %s %s._camOn'%(e2e.PLUGIN,RUN)])]+[f.holding(g)]
def alive(n):
    p0=g.pos(); rr('axis Vertical 1 0.6','wait 0.9','release all',errors_ok=True); p1=g.pos()
    a=val(rr('get %s Stats.HealthTarget'%ME)[0]); rr('call %s Stats.Hit 7 true Physical'%ME,'wait 0.3',errors_ok=True); b=val(rr('get %s Stats.HealthTarget'%ME)[0])
    print(n,'moved %.2f m'%(sum((x-y)**2 for x,y in zip(p0,p1))**.5),'health target',a,'->',b)
def files(sid): return sorted(os.listdir(str(e2e.CONFIG/'runs'/sid)))
S='e2e-g-arm'; n0=files(S)
for k in range(2):
    rr('restart '+S,'wait 2',errors_ok=True); print('hold',hp()); L=Log2()
    watch(S); print('in replay',hp()); leave(); print('after',hp()); own_lines(L,'own game is|xception|stands|held|hold')
alive('after replay in the wait'); shot('s7-a')
rr('call %s Stats.Hit 0 true Physical'%ME,errors_ok=True)
for d in (0.35,0.6,0.9):
    rr('restart '+S,'wait 2',errors_ok=True); L=Log2(); ask('watch '+S)
    p=real('key',d,'01','0.06',bg=True); rr('wait 0.2','call %s %s.Enter false'%(e2e.PLUGIN,CL('commandline')),errors_ok=True)
    p.wait(); rr('wait 2.5',errors_ok=True); print('ESC at',d,hp()); own_lines(L,'own game|xception|cancel|called off|WATCH|watch'); 
    if pr_('_camOn')=='True': print('STILL IN REPLAY'); leave()
    alive('ESC in loading')
print('runs files same',files(S)==n0)
