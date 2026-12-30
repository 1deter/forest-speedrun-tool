"""before every load: Steam closed, SteamAPI failed in this start's log, and the slot list looked at by me (ANONYMOUS); else nothing is loaded"""
import e2e,re,subprocess,time,os,lib as L
_ls=e2e.load_slot; first=[1]; BOX=L.S+"/box"
def load_slot(t,slot=e2e.SLOT,timeout=150):
    if e2e.in_game(t.game): return
    g=t.game
    if "steam.exe" in subprocess.run(["tasklist"],capture_output=True,text=True).stdout.lower() or "SteamAPI_Init() failed" not in (e2e.GAME_ROOT/"BepInEx/LogOutput.log").read_text("utf-8","replace"): raise e2e.Abort("Steam runs")
    time.sleep(10)
    for k in ("ingle","Continue (load)"):
        h=[re.search(r"#-?\d+",l)[0] for l in g.run("type UIButton 9999 max=60")[0].lines if k in l]
        print(k,h[:3],[str(q.error)[:80] for q in g.run("call %s GameObject.SendMessage OnClick"%h[0],"wait 1.5",errors_ok=True)],flush=True)
    ok=BOX+"/OK%d"%first[0]; im=L.pic("slots"); im.resize((1280,int(1280*im.size[1]/im.size[0]))).save(L.S+"/pics/slots.jpg"); print("slots picture",first[0],flush=True); first[0]+=1
    end=time.time()+600
    while not os.path.exists(ok) and time.time()<end: time.sleep(0.5)
    if not os.path.exists(ok): raise e2e.Abort("the slot list was not looked at")
    return _ls(t,slot,timeout)
e2e.load_slot=load_slot
