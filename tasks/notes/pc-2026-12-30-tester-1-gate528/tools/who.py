# who.py: does the running game have Steam, and which saves folder (never its name)
import sys,re; sys.path.insert(0,'scripts'); import e2e
g=e2e.Game()
for l in ("call static:ForestOverlay.Game.SteamState Initialized","call static:TheForest.Utils.SaveSlotUtils GetLocalSlotPath"):
    for b in g.run(l,errors_ok=True): t="\n".join(b.lines)+str(b.error or ""); print(l.split()[-1], re.sub(r"\d{5,}","(an account's folder)",t)[:200])
