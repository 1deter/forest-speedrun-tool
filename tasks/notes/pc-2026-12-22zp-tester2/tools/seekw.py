"""seekw.py <tag> <pic> [prefix]: in the replay that is on, the clock set to each live time (paused), a shot; pairs with the live shots; the end played"""
import b,sys,json
from PIL import Image,ImageDraw
tag,pic=sys.argv[1:3]; pre=sys.argv[3] if len(sys.argv)>3 else "o"; n=open("n.txt").read().strip(); P="call static:RD"+n+"Rep "; T=json.load(open("../out/%s.json"%tag))["T"]; N=[k for k in T if k!="l9"]; L=[]
for k in N: L+=[P+"At %.3f FirstPerson 100"%T[k],"wait .55","shot "+pre+k,"wait .1"]
L+=[P+"Go",P+"Seek 129","wait 3.5",P+"State","shot "+pre+"end","wait .2"]
for c,r in b.run("\n".join(L),90):
    if "State" in c or "rror" in " ".join(r): print(c[-50:],r[0][:260])
B=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\bridge"; o=Image.new("RGB",(1800,6*337))
for k,nm in enumerate(N):
    for j,p in enumerate(("",pre)):
        i=Image.open(B+"\\"+p+nm+".png").convert("RGB").resize((600,337)); ImageDraw.Draw(i).text((250,5),("RUN " if not j else "REPLAY ")+"%.1f"%T[nm],fill="red"); o.paste(i,((k%3)*600,(k//3)*2*337+j*337))
o.save("../out/"+pic,quality=82)
