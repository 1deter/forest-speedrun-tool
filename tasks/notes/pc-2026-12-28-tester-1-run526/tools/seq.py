# seq.py name step... : steps "k:3c" key, "c:x,y" click, "s:1" sleep, "p" picture; writes one sheet
import subprocess,sys,time; from PIL import Image
name=sys.argv[1]; pics=[]
for i,a in enumerate(sys.argv[2:]):
    if a=="p":
        f="C:/ForestCopies/t98/out/%s-%d.jpg"%(name,len(pics)); subprocess.run([sys.executable,"C:/ForestCopies/t98/win.py",f],capture_output=True); pics.append(f); continue
    k,v=a.split(":",1)
    if k=="s": time.sleep(float(v)); continue
    r=subprocess.run([sys.executable,"scripts/sendinput.py"]+(["key","0.15",v,"0.06"] if k=="k" else ["click","0.15"]+v.split(",")+["left","0.08"]),capture_output=True,text=True); 
    if r.returncode or "refus" in r.stdout or "not have" in r.stdout: print(a,r.stdout)
ims=[Image.open(f) for f in pics]; c=2 if len(ims)>1 else 1; w,h=ims[0].size
s=Image.new("RGB",(w*c,h*((len(ims)+c-1)//c)))
for i,m in enumerate(ims): s.paste(m,(i%c*w,i//c*h))
s.save("C:/ForestCopies/t98/out/%s.jpg"%name,quality=85)
