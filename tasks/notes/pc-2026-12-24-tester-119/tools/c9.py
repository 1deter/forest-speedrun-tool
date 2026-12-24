from g1 import *
def tape(): return re.findall(r"(\d+) object",R(["find Tape_Roll 8 max=2"]))
def ev(p): print("  ","\n   ".join(l[:260] for l in log(p,"xception|full speed|pickups - |failed")))
R(["setting perf.gameloads off"]); p=os.path.getsize(q.LOG); R(["restore zz-surf load"],90); cheat(); R(["tp 733.1 76.6 631.8 0","wait 3"]); print("before",tape(),P())
h=re.search(r"(#-?\d+) +\S*Tape_Roll\S*",R(["type PickUp 6"])); print(h and h.group(0))
if h: R(["call %s PickUp.GrabEnter"%h.group(1),"wait .3","press Take 5","wait 1"]); print("after Take",tape()); S("tp1",w=640)
p=os.path.getsize(q.LOG); R(["capture zz-tape","waitidle 10","restore zz-tape load"],90); print("after Full load",tape(),P()); S("tp2",w=640); ev(p)
p=os.path.getsize(q.LOG); R(["wait 3"]); print("3 s later",tape()); R(["restore zz-tape","waitidle 30"],60); print("after Quick load",tape()); ev(p)
