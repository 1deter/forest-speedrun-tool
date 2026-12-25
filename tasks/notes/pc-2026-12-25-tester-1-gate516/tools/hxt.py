# hxt.py on|off <ESC s> ...: ESC while a replay's start loads: when the axe is gone and back, game's clock, from Enter on WATCH
from q import *
foe=sys.argv[1]=='on'; god(); CLN=CL('commandline'); T='get static:UnityEngine.Time realtimeSinceStartup'
Q=[T,'get %s Inventory._equipmentSlots[0]._itemId'%ME,'get %s Inventory._itemViews[64]._held.activeInHierarchy'%ME]
if foe: rr('set static:Cheats NoEnemies false',errors_ok=True)
for d in [float(a) for a in sys.argv[2:]]:
    rs('e2e-g-ax3',2.5); go_flat(); eq(80); L=e2e.Log(); time.sleep(1); m=L.mark(); ask('watch e2e-g-ld2'); p=real('key',d,'01','0.06',bg=True); t0=float(val(rr(T,'call %s %s.Enter false'%(e2e.PLUGIN,CLN),errors_ok=True)[0]))
    rows=[]; e=time.time()+13; off=None; back=None; slot=None
    while time.time()<e:
        b=many(Q*8,timeout=40)
        for i in range(0,len(b),3):
            t,s,a=[val(x) for x in b[i:i+3]]; t=float(t)-t0
            if a=='False' and off is None: off=t
            if a=='True' and off is not None and back is None: back=t
            if s=='80' and back is not None and slot is None: slot=t
        if slot: break
    p.wait(stdout=None) if False else p.wait(); time.sleep(1.6); x=L.since(m)
    f1=lambda r:(re.search(r,x) or [None,'-'])[1]
    print('enemies %s ESC %.1f | axe gone %s, shown again %s, in the slot %s, empty %s | in game after %s, held %s, own game back %s after'%(sys.argv[1],d,*['%.2f'%q if q else '-' for q in (off,back,slot,(back-off) if back and off else None)],f1(r'in game after ([\d.]+) s'),f1(r'captured spot for ([\d.]+) s'),f1(r'own game is back, ([\d.]+) s')),flush=True)
