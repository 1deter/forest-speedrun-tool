from R import *
F="C:/Users/user/AppData/Local/Temp/claude/s/007227396162/scratchpad/keep/ce/20261223_170854_42.275.run.fpk"; T=[2.763,19.75,24.188,27.936]
pos=os.path.getsize(quick.LOG)
q(["tab close","select s-28a000000008","restart s-28a000000008","waitidle 20","wait .6"],60)
print(ask("~Rep Watch %s s-28a000000008"%F)[:200]); time.sleep(4.5)
import sys
VS=sys.argv[1:]; L=[]
for v in VS:
    for i,t in enumerate(T): L+=["~Rep At %.3f %s 1"%(t,v),"wait .3","shot v3_%s%d"%(v,i),"wait .05"]
q(L,60); log(pos)
B=(0,760,900,1080); o=Image.new("RGB",(700*len(VS),249*4))
for c,v in enumerate(VS):
    for i in range(4): m=Image.open(BR+"\\v3_%s%d.png"%(v,i)).convert("RGB").crop(B).resize((700,249)); ImageDraw.Draw(m).text((480,3),"%s %.1f"%(v,T[i]),fill="yellow"); o.paste(m,(c*700,i*249))
o.save("../out/v3.jpg",quality=85)
