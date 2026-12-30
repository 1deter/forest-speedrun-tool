exec(open("C:/ForestCopies/t104/c.py").read())
m=mark(); f=e2e.CONFIG/"savestates"; print([p.name for p in f.glob("e2e-t104*")])
run("tab close","tp 428 78.4 -4 0","wait 2","capture e2e-t104-y","wait 1")
def quick(n):
    for i in range(n): run("tp 440 80 -20 0","wait 1","restore e2e-t104-y","wait 2")
quick(5); a=mark(); run("restore e2e-t104-y load","wait 1"); end=time.time()+90
while not said(a,"finished: Mono") and time.time()<end: time.sleep(1)
time.sleep(3); quick(5); time.sleep(3)
print([int(re.search(r"done in (\d+) ms",l)[1]) for l in said(m,"in place: done in")])
for l in LOG.read_bytes()[m:].decode("utf-8","replace").splitlines():
    if "Point lists" in l or "xception" in l or "Savestate growth" in l: print(l[:220])
