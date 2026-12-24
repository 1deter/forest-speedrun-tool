from s1 import *
from PIL import ImageDraw
def nums(s): return [float(x) for x in re.findall(r"-?\d+\.?\d*",s or "")]
def track():
    L=float(G(M+"._layout.Left")); d=nums(G(M+"._dialShow._box")); return L,d
if __name__=="__main__":
    defaults()
    for a in ((2560,1440),(1920,1080),(1440,1080),(1024,768)):
        RES(*a); pt(a[0]/2,a[1]*.7); print(a,track(),G(I+"_blockRect"),G(M+"._view"))
