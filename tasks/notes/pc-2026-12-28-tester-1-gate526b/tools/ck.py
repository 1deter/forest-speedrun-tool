# ck.py <name> <crop x0 y0 x1 y1 in 1920 frame|-> [x y ...click] : real click then small picture
import sys,time;sys.path.insert(0,'scripts')
exec(open("C:/ForestCopies/t97/c.py").read())
n=sys.argv[1]; crop=sys.argv[2]
for a in sys.argv[3:]:
    x,y=a.split(","); print(subprocess.run([sys.executable,"scripts/sendinput.py","click","0.2",x,y,"left","0.12"],capture_output=True,text=True).stdout.strip()[-100:]); time.sleep(1.2)
run("shot t97-"+n); time.sleep(.6); im=Image.open(e2e.BRIDGE/("t97-%s.png"%n)).convert("RGB")
if crop!="-": im=im.crop(tuple(map(int,crop.split(","))))
im.thumbnail((800,800)); im.save("C:/ForestCopies/t97/out/v.jpg",quality=85)
