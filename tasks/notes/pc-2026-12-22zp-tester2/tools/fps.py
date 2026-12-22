"""fps.py <tag>: a fight at t16 surf, no pictures; frames and long frames between run seconds 22 and 62, then the finish"""
import b,re,sys
P="call static:RD"+open("n.txt").read().strip(); S="s-16a000000001"; F="ForestOverlay.Game.FrameTimer"
FC="get static:UnityEngine.Time frameCount"; RT="get static:UnityEngine.Time realtimeSinceStartup"; SP="call static:%s Spikes"%F
pts=[(655,-688,0),(648,-694,60),(640,-700,30),(646,-690,200),(652,-684,120),(655,-690,300)]
L=["set static:Cheats GodMode true","tab close","restart "+S,"waitidle 20","wait 1.5","tp 655 95.3 -688 0","wait .4",P+"Tr WakeAll 75"]
def leg(n): return [x for i in range(n) for x in ("wait 2.5","tp %s 95.3 %s %s 5"%pts[i%6])]
L+=leg(8)+["set static:%s SpikeMs 12"%F,SP,FC,RT]+leg(16)+[FC,RT,SP,"tp 650 97 -620 180","wait .6",SP,"set static:%s SpikeMs 25"%F]
v=[];s=[]
for c,r in b.run("\n".join(L),110):
    t=" ".join(r)
    if c in(FC,RT): v.append(float(re.search(r"= ([\d.E+]+)",t)[1]))
    elif c==SP: s.append(t[:330])
    elif "rror" in t: print(c,t[:150])
print(sys.argv[1],"%.0f frames in %.1f s = %.1f fps"%(v[2]-v[0],v[3]-v[1],(v[2]-v[0])/(v[3]-v[1]))); print(" fight:",s[1]); print(" finish:",s[2])
