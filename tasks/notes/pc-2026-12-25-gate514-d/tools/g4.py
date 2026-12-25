from g import *
T='get static:UnityEngine.Time realtimeSinceStartup'
P=[T]+['get %s Stats.CurrentArmorHP[%d]'%(ME,i) for i in range(4)]+['get %s Stats.Health'%ME]
def hurt(n,secs=7):
    """from now: when the pieces / health first go down by a cannibal; then one Hit by call"""
    a=[val(x) for x in many(P)]; t0=float(a[0]); first=None; e=time.time()+secs; v=a
    while time.time()<e:
        b=rr(*(P*10),errors_ok=True)
        for i in range(10):
            v=[val(x) for x in b[i*6:i*6+6]]
            if first is None and sum(map(float,v[1:]))<sum(map(float,a[1:]))-.5: first=round(float(v[0])-t0,2)
        if first is not None: break
    h0=[val(x) for x in many(P)][1:]; rr('call %s Stats.Hit 9 true Physical'%ME,'wait .3',errors_ok=True); h1=[val(x) for x in many(P)][1:]
    print('%-46s at start %s, hurt after %s s: %s | Hit 9: health %s -> %s | hold %s scale %s near %s'%(n,'/'.join(map(str,a[1:])),first,'/'.join(map(str,v[1:])),h0[-1],h1[-1],f.holding(g),ts(),[x[0] for x in cann()[:3]]),flush=True)
def space(): real('key',0.1,'39','0.1')
def play(): rr('restart e2e-g-camp','wait 1','axis Vertical 1 0.1','wait 0.15','release all',errors_ok=True)
def w(sid,how):
    ask('watch '+sid); p=real('key',how,'01','0.06',bg=True); rr('wait 0.35','call %s %s.Enter false'%(e2e.PLUGIN,CL('commandline')),errors_ok=True); p.wait()
LG=r"Deaths:|^.{0,40}Restart '|Replay camera|START STATE|unreadable|in place: starting|with a load|xception"
if __name__=='__main__':
    on(); L=Log2(); t=time.time()
    for c in sys.argv[2:]:
        if c=='esc': rr('restart e2e-g-camp','wait 1'); w('e2e-g-arm','1.35'); rr('wait 2'); print('hold',f.holding(g)); space(); hurt('ESC in the loading, then Space')
        if c=='escr': rr('restart e2e-g-camp','wait 1'); w('e2e-g-arm','2.2'); rr('wait 2'); print('hold',f.holding(g)); space(); hurt('ESC in the replay, then Space')
        if c=='plain': rr('restart e2e-g-camp','wait 1'); space(); hurt('RESTART, then Space')
        if c=='zone': rr('restart e2e-g-czo'); hurt('RESTART of a start zone spot')
        if c=='own': play(); w('e2e-g-arm','1.35'); rr('wait .6'); hurt('in play: ESC in the loading')
        if c=='ownr': play(); w('e2e-g-arm','2.2'); rr('wait .6'); hurt('in play: ESC in the replay')
        if c in('badesc','badrs','badplain'):
            F=e2e.CONFIG/'savestates'/'segments'/('e2e-g-arm.fosave' if c!='badplain' else 'e2e-g-cbad.fosave'); whole=F.read_bytes()
            try:
                F.write_bytes(whole[:200]); play()
                if c=='badplain': rr('restart e2e-g-cbad','wait .5',errors_ok=True); shot(sys.argv[1]+c); print('hold',f.holding(g)); space(); hurt('RESTART of an unreadable start, Space')
                else:
                    if c=='badesc': w('e2e-g-arm','2.6'); rr('wait .6')
                    else: print('on',watch('e2e-g-arm')); shot(sys.argv[1]+c); rr('restart e2e-g-camp','wait 1.5',errors_ok=True); print('cam',pr_('_camOn'),'hold',f.holding(g)); space()
                    hurt('unreadable start in WATCH, left by '+('ESC' if c=='badesc' else 'RESTART, Space'))
            finally: F.write_bytes(whole)
        if c=='state': rr('restore e2e-g-camp-src',timeout=40,errors_ok=True); hurt('a loaded savestate')
    shot(sys.argv[1]); logs_(L,LG); print('took %.0f'%(time.time()-t))
