from s7c import *
# where the armour goes: sampled one bridge line a frame, by the game's clock
P=['get static:UnityEngine.Time realtimeSinceStartup']+['get %s Stats.CurrentArmorHP[%d]'%(ME,i) for i in range(4)]+['get %s Stats.HealthTarget'%ME,'get %s Stats.Armor'%ME,'get %s %s._camOn'%(e2e.PLUGIN,RUN),'get static:UnityEngine.Time timeScale']
def sample(n,then=None):
    b=rr(*(P*n),errors_ok=True); out=[]
    for i in range(n): out.append([val(x) for x in b[i*len(P):(i+1)*len(P)]])
    return out
def show(s,t0):
    last=None
    for r in s:
        if r[1:]!=last: print('   %.2f'%(float(r[0])-t0),r[1:]); last=r[1:]
rr('set static:Cheats GodMode false','set static:Cheats NoEnemies false',errors_ok=True)
for how in sys.argv[1:]:
    print('==',how); L=Log2()
    b=rr('restart e2e-g-camp',errors_ok=True); s=[]
    for _ in range(5): s+=sample(12)
    t0=float(s[0][0]); show(s,t0)
    if how!='none':
        ask('watch e2e-g-arm'); print('  before WATCH',full()['hp'][:4])
        p=real('key',how,'01','0.06',bg=True); rr('wait 0.35','call %s %s.Enter false'%(e2e.PLUGIN,CL('commandline')),errors_ok=True); s=[]
        for _ in range(9): s+=sample(12)
        p.wait(); show(s,t0)
    x=full(); print('  end',x['hp'][:4],x['types'][:4],x['Stats.Armor'],x['hold'])
    own_lines(L,r'own game is|xception|hold ended|held after|rmour|start restored|cancelled|starting\.|in place: done|hit|damage')
