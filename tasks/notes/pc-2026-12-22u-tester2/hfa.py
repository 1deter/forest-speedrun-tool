"""hfa.py <n> <spot> A|B|CTL [movers]: restart, 3 s, off 10 s, on, compare at 0.1 / 2 / 10 s, then RESPAWN/STAY restarts"""
import b,sys
n,sp,mode=sys.argv[1:4]; mv=sys.argv[4] if len(sys.argv)>4 else ""; E="call static:RD%sHf "%n
L=["set static:Cheats GodMode true","setting game.enemies RESPAWN","restart "+sp,"wait 4","echo "+mode]
L+=[E+"Snap"] if mode in("CTL","RST") else [E+"OffA"] if mode=="A" else [E+"Keep true",E+"OffA"] if mode=="AK"  else [E+"Keep true",E+"SetKin true",E+"OffB "+mv] if mode=="BK" else [E+"OffB "+mv]
L+=["wait 5","shot h1",E+"Cmp off5s","wait 5"]
L+=[] if mode=="CTL" else [E+"On"+mode[0]]
L+=[E+"Cmp on0","wait 2",E+"Cmp on2s","shot h2","wait 8",E+"Cmp on10s","shot h3","call static:RD%sEn Brief"%n]
if mode=="RST": L=["set static:Cheats GodMode true","setting game.enemies RESPAWN",E+"Snap","restart "+sp,"wait 3",E+"Cmp RESPAWN_restart","setting game.enemies STAY DEAD","restart "+sp,"wait 3",E+"Cmp STAY_restart","wait 4","call static:RD%sEn Brief"%n,"setting game.enemies RESPAWN","restart "+sp,"wait 3","call static:RD%sEn Brief"%n]
for c,r in b.run("\n".join(L),110):
    r=[x for x in r if not x.startswith("ok (") and "screenshot" not in x and "__done" not in x]
    if c.startswith("call") or any("rror" in x for x in r): print(c[-22:],"|"," / ".join(r)[:900])
