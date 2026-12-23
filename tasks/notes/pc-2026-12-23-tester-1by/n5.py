"""n5.py <run file> <tag> ts...: WATCH that file at ts, first person, one strip"""
from ra import *
import sys
f,l,ts=sys.argv[1],sys.argv[2],[float(t) for t in sys.argv[3:]]; pos=os.path.getsize(quick.LOG)
f=os.path.abspath(f) if f!="n1" else json.load(open("../out/n1.json"))["f"]
print(ask("~Rep Watch %s %s"%(f.replace("\\","/"),S))[:60]); time.sleep(1.2)
q(sum([["~Rep At %.2f FirstPerson 1"%t,"wait .3","shot n5_%s%d"%(l,k),"wait .05"] for k,t in enumerate(ts)],[]),50); say(["~Rep Stop","wait .5"]); log(pos,r"xception|\[Error|Replay parts",200)
c=min(5,len(ts)); o=Image.new("RGB",(c*380,-(-len(ts)//c)*214))
for k,t in enumerate(ts):
    m=Image.open(BR+r"\n5_%s%d.png"%(l,k)).convert("RGB").resize((380,214)); ImageDraw.Draw(m).text((5,195),"%s %.2f"%(l,t),fill="yellow",stroke_width=2,stroke_fill="black"); o.paste(m,(k%c*380,k//c*214))
o.save("../out/n5_%s.jpg"%l,quality=78); print(o.size)
