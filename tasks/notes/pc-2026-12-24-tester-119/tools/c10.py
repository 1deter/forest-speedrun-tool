from g1 import *
def tape(): t=R(["find Tape_Roll 8 max=2"]); return re.findall(r"(\d+) object",t)+[l[:150] for l in t.splitlines() if "Tape_Roll" in l and l.startswith("#")]
def ev(p): print("  ","\n   ".join(l[:300] for l in log(p,"xception|ickup|failed|Quick load|estore")))
print("now",tape()); S("tp3",w=640)
for row in ("off","on"):
    R(["setting perf.gameloads "+row]); p=os.path.getsize(q.LOG); R(["restore zz-tape load","wait 2"],90); print(row,"after Full load",tape())
    p=os.path.getsize(q.LOG); R(["restore zz-tape","waitidle 30"],60); print(row,"after Quick load",tape()); R(["wait 4"]); print("  4 s later",tape()); ev(p)
R(["setting perf.gameloads off"])
