"""T-1770 set-up: a spot whose start state has 4 sticky bombs and modern arrows, one run on it"""
from bon import *; import shutil
M=G.mod(ab.RECORDER); ID="e2e-bonus"; SRC=e2e.CONFIG/"savestates"/"e2e-bonus-src.fosave"
G.run(*["set static:Cheats %s true"%c for c in ("GodMode","NoEnemies")],"tab close","call %s %s._timer.SelectComparison Best"%(P,M))
print("start bombs",bonus(29),"arrows",bonus(83,3))
x,y,z=G.pos()
print([b.error or b.lines for b in G.run("capture e2e-bonus-src",timeout=60)]); 
c=[p for p in e2e.CONFIG.rglob("e2e-bonus-src*")]; print(c)
