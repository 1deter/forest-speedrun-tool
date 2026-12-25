from s7c import *
from s7a_files import files
def lst(): return files('e2e-g-camp')+files('e2e-g-arm')+[(e2e.CONFIG/'runs'/'e2e-g-arm'/'unfinished.txt').read_text(errors='ignore').count('\n') if (e2e.CONFIG/'runs'/'e2e-g-arm'/'unfinished.txt').exists() else 0]
rr('set static:Cheats GodMode false','set static:Cheats NoEnemies false',errors_ok=True)
# (space delay, esc delay) seconds from the start of the input program; WATCH's Enter at about 0.5
for sp,esc in ((0.7,1.35),(0.9,1.6),(0.8,1.9),(1.1,2.6)):
    rr('restart e2e-g-camp','wait 2.5',errors_ok=True); a=full(); r0=lst(); L=Log2(); ask('watch e2e-g-arm')
    p=real('key',sp,'39','0.1',bg=True); q=real('key',esc,'01','0.06',bg=True)
    rr('wait 0.35','call %s %s.Enter false'%(e2e.PLUGIN,CL('commandline')),errors_ok=True); p.wait(); q.wait(); rr('wait 4',errors_ok=True)
    b=full(); on=pr_('_camOn'); print('== space',sp,'esc',esc,'on',on,'same',a==b,'' if a==b else diff(a,b),'runs same',r0==lst(),'near',[x[0] for x in cann()[:3]])
    own_lines(L,'own game is|xception|cancel|not started|put back at|Replay camera|attempt|hold ended|held after')
    if on=='True': leave(); print('left',full()==a)
shot('camp2')
