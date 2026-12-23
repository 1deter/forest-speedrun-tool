"""gb.py x z1 z2 [shot]: a defensive gate along z at x"""
from R import *
def gate(x,z1,z2):
    y=[float(ask("~Rep Ground %s %s"%(x,z)).strip().strip(chr(34))) for z in (z1,z2)]
    say(["tp %s 95.6 %s 270 0"%(x+5,(z1+z2)/2),"wait .4","~Bu Make WallDefensiveGate","wait .8","~Bu Points %s,%.2f,%s/%s,%.2f,%s"%(x,y[0],z1,x,y[1],z2),"wait .4","~Bu Place","wait 1","~Bu Build","wait 1.5"],w=400)
if __name__=="__main__":
    x,a,b=map(float,sys.argv[1:4]) if False else [float(v) for v in __import__("sys").argv[1:4]]
    gate(x,a,b); say(["type WallDefensiveGate 60","shot gb","wait .2"],w=700); Image.open(BR+"\\gb.png").convert("RGB").resize((800,450)).save("../out/gb.jpg")
