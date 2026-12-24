import re,sys,statistics as S
R={}
for l in open(sys.argv[1]):
    m=re.search(r"\d\d([GMS]) maxdt (\S+) .*CTL (\S+) run (\S+) game (\S+) spikes (\[.*\]) priv (\S+)",l)
    if m: R.setdefault(m[1],[]).append((float(m[3]),float(m[4]),float(m[5]),eval(m[6]),float(m[7]),m[2]))
f=lambda v:"%.3f (%.3f-%.3f)"%(S.median(v),min(v),max(v))
for k in "GMS":
    r=R[k]; print(k,len(r),"ctl",f([x[0] for x in r]),"run",f([x[1] for x in r]),"game",f([x[2] for x in r]),"maxdt",{x[5] for x in r},"n freezes",[len(x[3]) for x in r],"ms",sorted(s[0] for x in r for s in x[3]),"at",sorted({s[1] for x in r for s in x[3]}),"priv",min(x[4] for x in r),max(x[4] for x in r))
