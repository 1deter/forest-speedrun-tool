"""fw.py <spot> <tag> [clear]: restart, touch nothing for 6 s, then W; log per change / 0.1 s, plugin log lines, sounds"""
import wp,sys,os
s,tag=sys.argv[1:3]; F="call static:RD524Fw "; O="C:/ForestCopies/x3/out/fw_%s.txt"%tag
L=["R.Stop","call static:RD524Hp World true","set static:Cheats GodMode true","select "+s,"wait 0.5",F+"On "+O,F+"Note RESTART","restart "+s,"wait 0.5","shot fw%s0"%tag,"wait 1.5","shot fw%s1"%tag,"wait 3.2","shot fw%s2"%tag,F+"Mark W_DOWN","axis Vertical 1 0.6","wait 0.1","shot fw%s3"%tag,"wait 0.4","shot fw%s4"%tag,"wait 1.2",F+"Off"]
for c,t in wp.go("\n".join(L),50,True):
    if "rror" in t: print(c[-60:],"=>",t[:200])
print(open(O).read()[:14000])
