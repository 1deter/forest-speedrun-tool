from g1 import *
def at(spot,tag,body,cam,secs=25):
    """replay of <spot> with the own body standing at <body>, camera at <cam>"""
    p=os.path.getsize(q.LOG)
    if on(): esc()
    R(["tab close","select "+spot,"go "+spot,"wait 1","tp "+body,"wait 2","call %s.ToggleReplayCamera"%PM])
    for _ in range(20):
        if on(): break
        time.sleep(.2)
    if not on(): raise SystemExit("no WATCH")
    free(*cam); S(tag+"0",w=900); rec(tag,secs,120); time.sleep(secs+1.2); S(tag+"1",w=900); esc(); print("\n".join(log(p,"live animals|xception")[-4:]))
