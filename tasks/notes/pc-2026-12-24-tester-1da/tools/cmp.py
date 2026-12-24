import re,statistics as S,sys
for v in sys.argv[1:]:
    L=[l for l in open("rk_%s.txt"%v).read().split("\n") if "frames" in l]; q=lambda p,k:[float(re.search(k+r" ([\d.]+)",l)[1]) for l in L if l.startswith(p)]
    d=S.median(q("  replay","median"))-S.median(q("  live","median"))
    print(v,"replay mean %.3f, median %.3f (%.3f-%.3f) | live median %.3f | replay-live %.3f"%(S.mean(q("  replay","mean")),S.median(q("  replay","median")),min(q("  replay","median")),max(q("  replay","median")),S.median(q("  live","median")),d),"WATCH",q("WATCH","top"),"ESC",q("ESC","top"),"first",q("first","top"))
