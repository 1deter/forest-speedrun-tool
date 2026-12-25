# ESC while a replay loads: when the axe is back, by the game's clock, from the frame the world is back
from q import *
god(); rr('set static:Cheats NoEnemies false'); CLN=CL('commandline'); T='get static:UnityEngine.Time realtimeSinceStartup'
Q=[T,'get %s %s._camOn'%(e2e.PLUGIN,RUN),'get %s Inventory._equipmentSlots[0]._itemId'%ME,'get %s Inventory._itemViews[64]._held.activeInHierarchy'%ME]
for d in [float(a) for a in sys.argv[1:]]:
    rs('e2e-g-ax3',3); go_flat(); eq(80); A=snap(); L=Log2(); ask('watch e2e-g-ld2'); p=real('key',d,'01','0.06',bg=True); a=time.time(); rr('call %s %s.Enter false'%(e2e.PLUGIN,CLN),errors_ok=True)
    last=None; t0=None; e=time.time()+11
    while time.time()<e:
        b=many(Q*8,timeout=40)
        for i in range(0,len(b),4):
            v=[val(x) for x in b[i:i+4]]; k=tuple(v[1:])
            if t0 is None: t0=float(v[0])
            if k!=last: print('ESC at',d,'%.2f s'%(float(v[0])-t0),'in replay',v[1],'right hand',v[2],'axe shown',v[3],flush=True); last=k
    p.wait(); st('hx-%s'%d,False)
    print('  DIFF',diff(A,snap()),loghands(),e2e.fmt(g.pos())); shot('hx-%s'%d)
    for x in L.since(r'held the player|in game after|equipped again|Replay|own game|hands|xception'):
        if 'Bridge #' not in x: print('  LOG',re.sub(r'^\[[^]]*\] *','',x)[:220])
