"""pd.py <folder> <tagA> <tagB>: mean and worst-tile difference of the same frames, top strip and bar left out"""
import sys; from pathlib import Path; from PIL import Image,ImageChops
f=Path(sys.argv[1])
for p in sorted(f.glob(sys.argv[2]+"_*.png")):
    q=f/p.name.replace(sys.argv[2],sys.argv[3],1)
    if not q.exists(): continue
    d=ImageChops.difference(Image.open(p).convert("L"),Image.open(q).convert("L")).crop((0,40,1300,940)); s=d.resize((26,18),Image.BOX); m=list(s.getdata()); k=max(range(len(m)),key=m.__getitem__); print(p.name,"mean %.2f worst tile %d at %d,%d"%(sum(m)/len(m),m[k],k%26*50,40+k//26*50))
