from k import *
rr('call TitleSceneMain/TitleScreen TitleScreen.OnSinglePlayer','wait 1','call TitleSceneMain/TitleScreen TitleScreen.OnNewNormalGame',errors_ok=True)
e=time.time()+48
while time.time()<e:
    time.sleep(3)
    try: s=g.status()
    except Exception as x: s={'raw':str(x)[:80]}
    if s.get('scene','').startswith('Forest') and s.get('player'): break
print(s['raw'][:200]); shot('ng0'); view()
