"""slot.py: opens the slot list, compares 'ANONYMOUS' and the build id 12345678 with a picture I looked at, loads slot 1 only if both match"""
from h import *
from PIL import ImageChops
import subprocess,warnings; warnings.simplefilter("ignore")
subprocess.run([sys.executable,"sl1.py"],capture_output=True)
a=Image.open(SH+"/sl.jpg"); b=Image.open("../../slref.jpg"); ok=a.size==b.size
for box in((40,190,265,215),(815,495,890,506)): 
    v=sum(1 for p in ImageChops.difference(a.crop(box),b.crop(box)).convert("L").getdata() if p>60); print("differs",v); ok=ok and v<25
if not ok: raise SystemExit("NOT THE LIST I KNOW: nothing loaded")
print(subprocess.run([sys.executable,"load.py","1"],capture_output=True,text=True).stdout[-40:].strip())
