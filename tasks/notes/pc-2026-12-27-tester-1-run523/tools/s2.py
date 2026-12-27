exec(open("C:/ForestCopies/t89/size.py").read())
import subprocess; from PIL import Image
P=lambda:g.get("static:PlayerPreferences","Fov")
rows={"RESOLUTION":277,"PRESET":330,"EYE ADAPTATION, LEGACY":382,"V-SYNC, ON":487,"WINDOW MODE":539,"MAX FRAME RATE, 60":592}
xs={"RESOLUTION":645,"PRESET":655,"EYE ADAPTATION, LEGACY":681,"V-SYNC, ON":703,"WINDOW MODE":637,"MAX FRAME RATE, 60":581}
s.bring_to_front(); s.point_at(1500,900); time.sleep(.4); g.run("shot h0"); time.sleep(.5)
B=e2e.BRIDGE; base=Image.open(B/"h0.png").convert("RGB")
from PIL import ImageChops
for k,y in rows.items():
    s.point_at(xs[k],y); time.sleep(.5); g.run("shot h1"); time.sleep(.5)
    d=ImageChops.difference(base,Image.open(B/"h1.png").convert("RGB")).convert("L").point(lambda v:255 if v>40 else 0).crop((0,240,900,1000)).getbbox()
    print("pointer on %-24s y %d: lit"%(k,y),(d and (d[0],d[1]+240,d[2],d[3]+240)),"centre y",d and (d[1]+d[3])/2+240,flush=True)
print("Fov before",P()); subprocess.run([sys.executable,"scripts/sendinput.py","click","0.2","560","433","left","0.1"],capture_output=True); time.sleep(.6); print("Fov after a press at the bar's (560,433)",P())
