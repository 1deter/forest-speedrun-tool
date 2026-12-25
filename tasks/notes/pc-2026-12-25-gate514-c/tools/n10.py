from k import *
# plain RESTART next to cannibals: armour by the game's clock, one line a frame
T=sys.argv[1]; P=['get static:UnityEngine.Time realtimeSinceStartup']+['get %s Stats.CurrentArmorHP[%d]'%(ME,i) for i in range(4)]+['get %s Stats.Health'%ME]
rr('set static:Cheats GodMode false','set static:Cheats NoEnemies false',errors_ok=True)
try:
    for k in range(int(sys.argv[2])):
        L=Log2(); s=[]
        if len(sys.argv)>3: rr('axis Vertical 1 0.2','wait 1.2','release all',errors_ok=True); print('  in play before it',[val(x) for x in many(P[1:])])
        rr('restart e2e-g-camp',errors_ok=True)
        for _ in range(3):
            b=rr(*(P*20),errors_ok=True); s+=[[val(x) for x in b[i*len(P):(i+1)*len(P)]] for i in range(20)]
        t0=float(s[0][0]); last=None; o=[]
        for r in s:
            if r[1:]!=last: o.append('%.2f %s hp %s'%(float(r[0])-t0,'/'.join(map(str,r[1:5])),r[5])); last=r[1:]
        time.sleep(1.5); e=[val(x) for x in many(P[1:])]
        print(T,k+1,'holding',f.holding(g),'|',' | '.join(o),'| last read %.2f, 1.5 s on: %s'%(float(s[-1][0])-t0,e),flush=True)
        if k==0: shot(T+'-10'+(sys.argv[3] if len(sys.argv)>3 else ''))
        if k==0: own_lines(L,r'held after|first input|rmour|damage|in place: done')
finally: god()
