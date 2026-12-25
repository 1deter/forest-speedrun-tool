from s7c import *
LP=r'Deaths:|cancelled|not started|own game is|xception|START STATE|not restored|too long|start restored'
def on(): rr('set static:Cheats GodMode false','set static:Cheats NoEnemies false',errors_ok=True)
def god(): rr('set static:Cheats GodMode true','set static:Cheats NoEnemies true',errors_ok=True)
def ts(): return val(rr('get static:UnityEngine.Time timeScale')[0])
def logs_(L,pat=LP):
    for x in L.since(pat):
        if 'Bridge #' not in x: print('  LOG',re.sub(r'^\[Info\s*:\s*[^\]]*\]\s*','',x)[:200])
