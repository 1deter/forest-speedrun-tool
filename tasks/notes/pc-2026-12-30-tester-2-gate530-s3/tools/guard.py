"""before every load: the game's own word that it reads saves folder 0 (Steam closed); else nothing is loaded"""
import e2e,re,subprocess
_ls=e2e.load_slot
def load_slot(t,slot=e2e.SLOT,timeout=150):
    if e2e.in_game(t.game): return
    a=" ".join(t.game.run("call static:TheForest.Utils.SaveSlotUtils GetLocalSlotPath")[0].lines)
    st="steam.exe" in subprocess.run(["tasklist"],capture_output=True,text=True).stdout.lower()
    log=(e2e.GAME_ROOT/"BepInEx/LogOutput.log").read_text("utf-8","replace")
    ok="/SKS/TheForest/0/" in a and "SteamAPI_Init() failed" in log and not st
    open("C:/ForestCopies/t2-530/guard.txt","a").write("%s | steam runs %s | init failed %s | ok %s\n"%(a,st,"SteamAPI_Init() failed" in log,ok))
    if not ok: raise e2e.Abort("not the anonymous saves: "+a)
    return _ls(t,slot,timeout)
e2e.load_slot=load_slot
