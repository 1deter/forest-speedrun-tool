"""far1.py rec|long|watch <x> <name>: T-1226 reads"""
from R import *
import sys
S="s-28a000000008"; O="C:/ForestCopies/t45/out/"
if sys.argv[1:2]==["rec"]:
    r=Script("fA",S); r.shot("start",.1); r.do("axis Vertical 1 3"); r.shot("walk",3); r.shot("still",3); r.shot("still 2",5); r.go()
if sys.argv[1:2]==["long"]:
    r=Script("fB",S); r.do("~Go Go -350 -693 16")
    for i in range(17): r.shot("%d"%i,3.5)
    r.do("wait 4"); r.go()
if sys.argv[1:2]==["watch"]:
    x=float(sys.argv[2]); n=sys.argv[3]; y=float(ask("~Go Gy %s -693"%x).strip('"'))+2.4; assert y>40
    j=json.load(open("../out/fA.json")); pos=os.path.getsize(quick.LOG)
    m=sys.argv[4]   # body, loc, both
    mv={"body":["~Far ToCam"],"loc":["~Far LocFollow true"],"full":["~Far LocFollow true","~Far Full"],"both":["~Far ToCam","~Far LocFollow true"]}[m]
    say(["select "+S,"tp %s %.1f -693 90 0"%(x,y),"wait 4","player","~Far On %sfar_%s.txt 0"%(O,n),"wait 1","~Rep Watch %s %s"%(j["f"].replace("\\","/"),S),"wait 2.5","shot %s_a"%n]+mv+["wait .6","shot %s_b"%n,"wait 1.5","shot %s_c"%n,"wait 6","shot %s_d"%n,"~Far Near %snear_%s.txt"%(O,n),"~Far Off"],400,100)
    say(["~Rep Stop","wait 1.5","player","shot %s_e"%n])
    ns=["%s_%s"%(n,c) for c in "abcd"]; o=Image.new("RGB",(1920,1080))
    for i,k in enumerate(ns): o.paste(Image.open(BR+"\\"+k+".png").convert("RGB").resize((960,540)),(i%2*960,i//2*540))
    o.save("../out/%s.jpg"%n,quality=80)
if sys.argv[1:2]==["longwatch"]:   # <name> <D>
    n,D=sys.argv[2:4]; j=json.load(open("../out/fB.json"))
    say(["select "+S,"tp 650 95.1 -693 270 0","wait 2","~Rep Watch %s %s"%(j["f"].replace("\\","/"),S),"wait 1","~Far On %sfar_%s.txt %s"%(O,n,D),"~Far LocFollow true","wait 30","shot %s_a"%n,"wait 32","shot %s_b"%n,"~Far Off","player","~Rep Stop","wait 1"],300,110)
