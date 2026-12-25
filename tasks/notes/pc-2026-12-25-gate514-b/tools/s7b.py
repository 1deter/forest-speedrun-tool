from lab import *
W='static:TheForest.Utils.Scene'
def near():
    b=rr('type mutantScriptSetup 60 max=12',errors_ok=True)[0]; return b.lines
if __name__=='__main__':
    rr('restart e2e-g-arm','wait 1','set static:Cheats GodMode true','set static:Cheats NoEnemies false','axis Vertical 1 0.2','wait 0.3','release all','tp 523 56.3 10 180','wait 8',errors_ok=True)
    e=time.time()+40
    while time.time()<e and int(val(rr('get %s MutantControler.activeCannibals.Count'%W)[0]) or 0)<3: time.sleep(1)
    print('active',val(rr('get %s MutantControler.activeCannibals.Count'%W)[0]))
    for b in rr('get %s MutantControler.activeCannibals'%W,'player'): print('\n'.join(b.lines)[:900])
    print('\n'.join(near())); shot('camp0')
