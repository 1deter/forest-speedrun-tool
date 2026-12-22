import os,sys
from PIL import Image,ImageStat
def b(tag,a,z,n=14):
    L=sorted(float(f[:-4]) for f in os.listdir(r"..\fr\%s"%tag) if f.endswith("jpg")); L=[x for x in L if a<=x<=z]; L=L[::max(1,len(L)//n)]
    return [(round(x,1),round(ImageStat.Stat(Image.open(r"..\fr\%s\%07.3f.jpg"%(tag,x)).convert("L").crop((0,60,700,460))).mean[0],1)) for x in L]
if __name__=="__main__":
    for t in sys.argv[3:]: print(t,b(t,float(sys.argv[1]),float(sys.argv[2])))
