# step 9: a cave in and out on foot through Cave 5's door, no replay
from g8 import *
WALK='static:ForestOverlay.Game.CaveDoorWalk'
def walking(): return val(rr('get %s On'%WALK)[0])=='True'
def through(inside):
    e=time.time()+15
    while time.time()<e:
        if not walking() and (val(rr('get %s IsInCaves'%ME)[0])=='True')==inside: return True
        time.sleep(.2)
    return False
def go_in():
    foes(); rr('release all','tab close','tp 598.94 69.11 940.89 104','wait 5',errors_ok=True); foes(); look('outside'); rr('axis Vertical 1 2.5','wait 2.7','press Take','wait 0.6',errors_ok=True); print('  walk began',walking(),'through',through(True),e2e.fmt(g.pos()),flush=True)
def go_out(yaw=None):
    if yaw is not None: p=g.pos(); rr('tp %.2f %.2f %.2f %s'%(p[0],p[1]+.05,p[2],yaw),'wait 0.8',errors_ok=True)
    for k in range(6):
        rr('press Take','wait 0.6',errors_ok=True)
        if walking(): break
        rr('axis Vertical 1 0.4','wait 0.6',errors_ok=True)
    w=walking(); print('  walk out began',w,'after',k,'steps; through',through(False) if w else None,e2e.fmt(g.pos()),flush=True); return w
if __name__=='__main__':
    rs('e2e-g-ax3',2.5); L=Log2(); go_in(); look('in +1',pic='g9-in'); time.sleep(33); look('in +35'); w=go_out(284); shot('g9-out'); time.sleep(3); look('out +3'); time.sleep(7); look('out +10',pic='g9-out10'); logs_(L); sheet('g9','g9-in','g9-out','g9-out10',w=640)
