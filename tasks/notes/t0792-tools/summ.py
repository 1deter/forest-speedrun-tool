# summary of one experiment: seed/k timeline, the spawner setups against the stream
import sys,re,json
from parse import parse_out
from rng import search
from predict import stream,setup_at
def spawners(final):
    txt=open(final,encoding="utf-8").read()
    order=re.findall(r"allSkinnySpawns\[(\d)\]\.Transform\.position = \(([^)]*)\)",txt)
    sp=txt.split("==SPAWNERS")[1] if "==SPAWNERS" in txt else ""
    blocks=re.findall(r"amount_female_skinny = (\d+).*?amount_male_skinny = (\d+).*?leader = (\w+).*?sleepingSpawn = (\w+).*?allMembers\.Count = (\d+).*?Transform\.position = \(([^)]*)\)",sp,re.S)
    bypos={b[5]:b for b in blocks}
    out=[]
    for i,pos in order:
        b=bypos.get(pos)
        out.append((int(b[0]),int(b[1]),b[2]=="True",b[3]=="True",int(b[4]),pos) if b else None)
    n=re.search(r"activeCannibals\.Count = (\d+)",txt)
    p=re.findall(r"Transform\.position\.([xyz]) = ([-\d.]+)",txt)
    return out,(int(n.group(1)) if n else None),p
def main(tag,lo=0,hi=3000,kmax=14000,verbose=False):
    recs=parse_out(tag+".out")
    states=[r[2] for r in recs if r[1]=="rnd" and r[2]]
    f=search(list(set(states)),lo=lo,hi=hi,kmax=kmax)
    rows=[]; tsl=None; cnt=None
    for i,kind,v in recs:
        if kind=="tsl": tsl=v
        elif kind=="cnt": cnt=v
        elif kind=="rnd" and v: rows.append([i,tsl,cnt,f.get(v)])
    # last reseed before the first spawner
    first_spawn=next((j for j,r in enumerate(rows) if r[2] and r[2]>0),len(rows)-1)
    # seeds timeline (compressed)
    seq=[]; 
    for j,r in enumerate(rows):
        sd=r[3][0] if r[3] else None
        if not seq or seq[-1][0]!=sd: seq.append([sd,r[1],r[3][1] if r[3] else None,1,j])
        else: seq[-1][3]+=1
    print("seed runs (seed, tsl at first read, k, frames):"," ".join("%s@%s/k%s x%d"%(a,b,c,d) for a,b,c,d,_ in seq[-14:]))
    last=seq[-1]; S=last[0]
    j0=last[4]
    print("last seed %s first read idx %d tsl~%s ; frames in run %d ; final k %s"%(S,j0,rows[j0][1],last[3],rows[-1][3]))
    if S is None: return
    ws=stream(S,30000)
    # per-frame dk; frames whose dk exceeds base
    ks=[(r[0],r[1],r[2],r[3][1]) for r in rows[j0:] if r[3]]
    dks=[(ks[i][0],ks[i][1],ks[i][2],ks[i-1][3],ks[i][3]-ks[i-1][3], ks[i][0]-ks[i-1][0]) for i in range(1,len(ks))]
    import collections
    c=collections.Counter(d[4] for d in dks if d[5]==1)
    print("dk per frame histogram (consecutive frames):",sorted(c.items())[:12])
    sp,n,pos=spawners(tag+".final")
    print("cannibals",n,"player",pos)
    print("spawners (f,m,leader,sleeping,members):",[x[:5] if x else None for x in sp])
    # window of the setup: reads where cnt goes 0 -> 6
    idx0=next((i for i,d in enumerate(dks) if d[2] and d[2]>0),None)
    # print frames with dk>=4 between tsl of cnt first>0 -1.0 and cnt==6 +0.3
    t_first=next((d[1] for d in dks if d[2] and d[2]>0),None)
    t_six=next((d[1] for d in dks if d[2]==6),None)
    print("first cnt>0 read at tsl",t_first,"cnt 6 at tsl",t_six)
    big=[d for d in dks if d[1] is not None and t_first is not None and t_first-0.9<=d[1]<=(t_six or t_first)+0.15 and (d[4]>=4 or verbose)]
    for d in big:
        k0=d[3]
        cands=[]
        for off in range(0,max(1,d[4]-1)):
            fmo=setup_at(ws,k0+off)
            cands.append("k%d+%d:f%d m%d L%s u%d"%(k0,off,fmo[0],fmo[1],"T" if fmo[2] else "F",fmo[3]))
        print("  frame #%d tsl~%s cnt~%s k %d -> %d (dk %d, gap %d cmds): %s"%(d[0],d[1],d[2],k0,k0+d[4],d[4],d[5]," | ".join(cands[:8])))
if __name__=="__main__":
    main(sys.argv[1],*[int(x) for x in sys.argv[2:5]])
