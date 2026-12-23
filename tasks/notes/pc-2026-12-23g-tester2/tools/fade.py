"""fade.py: with the replay paused at a moment with lines: bar away, a key brings it back, then pictures through the fade; the hide by a second key"""
from hy import *
j=json.load(open("../out/hy.json")); T=j["T"]; M="BepInEx_Manager OverlayPlugin._host._modules[practicerun]."; A="get "+M+"_barAlpha"
q(["select "+S,"restart "+S,"waitidle 20","wait .5"]); print(ask("~Rep Watch %s %s"%(j["f"].replace("\\","/"),S))[:90])
o=q(["~Rep At %.3f FirstPerson 1"%T[8][0],"wait 1.5",A,"shot fd_up","wait 6",A,"shot fd_away","wait .2","call "+M+"TouchBar","wait .05",A,"shot fd_key"]+sum([["call "+M+"TouchBar","wait %.2f"%(2.98+.04*i),A,"shot fd_%d"%i] for i in range(7)],[]),90)
v=[float(re.search(r"= (-?[\d.E-]+)",r[0])[1]) for c,r in o if c==A]; print(v)
n=["fd_up","fd_away","fd_key"]+["fd_%d"%i for i in range(7)]
mid=[i for i,a in enumerate(v) if .1<a<.95]; pick=[0,1,2]+mid[:3]; print("mid",mid)
o=Image.new("RGB",(1920,2*270*3)) ; w=640; h=360; o=Image.new("RGB",(3*w,-(-len(pick)//3)*h))
for i,k in enumerate(pick):
    m=Image.open(BR+"\\%s.png"%n[k]).convert("RGB").crop((0,700,676,1080)).resize((w,h)); ImageDraw.Draw(m).text((330,3),"%s bar %.2f"%(n[k],v[k]),fill="yellow",stroke_width=2,stroke_fill="black"); o.paste(m,(i%3*w,i//3*h))
o.save("../out/fade.jpg",quality=88)
