import re,os,time,quick as q
SP=open("SURF").read(); A="get static:Scene MutantControler.activeCannibals.Count"; out=open(r"..\notes\pr107-cannibals.txt","a")
def run(lab,cmds):
    pos=os.path.getsize(q.LOG); t=q.bridge(cmds+["wait 2",A]); n=int(q.num([l for l in t.splitlines() if ".Count =" in l])); time.sleep(.3)
    l=q.log_since(pos); pl=re.findall(r"families: [^|]*\| positions: (\d+ of \d+) placed",l); nf=re.findall(r"[^|]*not (?:found|placed)[^|]*",l)
    ex=set(re.findall(r"[^\n]*Exception[^\n]*|\[Error[^\n]*",l)); s="%s: count 2 s later %d, placed %s%s"%(lab,n,pl," | "+" / ".join(e[:200] for e in ex) if ex else ""); print(s,flush=True); out.write(s+"\n")
for i in range(10): run("restart %d"%(i+1),["restart "+SP])
for i in range(5): run("pair 0.8 s %d"%(i+1),["restart "+SP,"wait 0.8","restart "+SP])
print(q.bridge(["restart "+SP,"wait 3","type animalAI all max=30","type animalHealth max=30"])[-3500:])
