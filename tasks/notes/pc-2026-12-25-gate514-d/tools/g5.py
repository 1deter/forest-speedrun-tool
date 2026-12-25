from g4 import *
def follow(n,s):
    t=time.time(); out=[]
    while time.time()-t<s:
        out.append('%.0fs %s %s'%(time.time()-t,[x[0] for x in cann()[:3]],'/'.join(str(val(x)) for x in many(P)[1:]))); time.sleep(1.2)
    print(n,'\n   '+'\n   '.join(out),flush=True)
def zone(): rr('restart e2e-g-czo','wait .3',errors_ok=True)
on(); L=Log2(); t=time.time()
for c in sys.argv[2:]:
    if c=='follow': rr('restart e2e-g-camp','wait 1'); w('e2e-g-arm','1.35'); rr('wait 2'); space(); follow('ESC in the loading, Space',14)
    if c=='followp': rr('restart e2e-g-camp','wait 1'); space(); follow('plain RESTART, Space',14)
    if c=='own': zone(); w('e2e-g-arm','1.35'); rr('wait .6'); hurt('zone spot, in play: ESC in the loading')
    if c=='ownr': zone(); w('e2e-g-arm','2.2'); rr('wait .6'); hurt('zone spot, in play: ESC in the replay')
    if c=='state': zone(); rr('restore e2e-g-camp-src',timeout=40,errors_ok=True); hurt('a loaded savestate')
    if c=='badesc':
        F=e2e.CONFIG/'savestates'/'segments'/'e2e-g-arm.fosave'; whole=F.read_bytes()
        try: F.write_bytes(whole[:200]); zone(); w('e2e-g-arm','2.6'); rr('wait .6'); hurt('unreadable start in WATCH, left by ESC')
        finally: F.write_bytes(whole)
shot(sys.argv[1]); logs_(L,r'Deaths:|own game is|: off - |cancelled|unreadable|xception'); print('took %.0f'%(time.time()-t))
