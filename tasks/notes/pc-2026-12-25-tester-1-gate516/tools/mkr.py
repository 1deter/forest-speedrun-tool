from q import *
SG=e2e.CONFIG/'savestates'/'segments'
def rec(sid,play=1.5):
    rf=e2e.CONFIG/'runs'/sid; n=len(list(rf.glob('*.run*'))) if rf.exists() else 0
    rr('release all','tab close','select '+sid,'restart '+sid,timeout=60,errors_ok=True); e=time.time()+15
    while not f.holding(g) and time.time()<e: time.sleep(.2)
    h=f.holding(g); rr('wait 0.3','axis Vertical 1 0.4','wait %s'%(.6+play),'release all','tp %.2f %.2f %.2f 270'%(f.END,f.Y,f.Z),'wait 0.2',errors_ok=True); e=time.time()+8
    while time.time()<e and not(rf.exists() and len(list(rf.glob('*.run*')))>n): time.sleep(.2)
    print(sid,'held',h,'files',[p.name for p in rf.glob('*.run*')],flush=True)
    rr('call %s %s.CloseResults'%(e2e.PLUGIN,g.mod('runresults')),'tab close',errors_ok=True)
if __name__=='__main__':
    god(); print('own runner:',end=' '); 
    p=e2e.CONFIG/'segments'/'e2e.txt'
    if 'e2e-g-cld' not in p.read_text():
        e2e.segments(ctx(),f.spot('e2e-g-cld',535.13,60.46,21.67,yaw=180,start='event first-input',more='restore  = load')); shutil.copyfile(SG/'e2e-g-camp.fosave',SG/'e2e-g-cld.fosave'); rr('wait 1')
    for s in sys.argv[1:]:
        if s=='e2e-g-cld': rr('set static:Cheats NoEnemies false',errors_ok=True)
        rec(s)
