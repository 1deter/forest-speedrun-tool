import b,sys
P="call static:RD%sEn Brief"%sys.argv[1]; R="restart "+sys.argv[2]
def q(t): return ["echo == "+t,P]
L=["setting game.enemies RESPAWN",R,"wait 3"]+q("RESPAWN restart")+["setting game.enemies STAY DEAD","wait 1"]+q("switched to STAY, no restart")+[R,"wait 3"]+q("STAY restart A, no replay")+[R,"wait 3"]+q("STAY restart B")+["setting game.enemies RESPAWN",R,"wait 3"]+q("back to RESPAWN")
for c,r in b.run("\n".join(L),110):
    r=[x for x in r if "ok (" not in x and "__done" not in x]
    if c.startswith("call"): print("   "+" / ".join(r)[:260])
    elif c.startswith("echo =="): print(c)
