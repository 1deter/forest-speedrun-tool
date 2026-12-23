"""pick.py <name> x,y ..: clicks, a crop after each, side by side; then the profile state"""
import sys,hp
from h import *
n=sys.argv[1]; L=[]
for i,a in enumerate(sys.argv[2:]):
    click(*map(int,a.split(","))); time.sleep(.55); S(n+str(i),(0,60,460,560),460,.05); L.append(Image.open(SH+"/%s%d.jpg"%(n,i)))
o=Image.new("RGB",(460*len(L),500)); [o.paste(m,(460*i,0)) for i,m in enumerate(L)]; o.save(SH+"/%s.jpg"%n,quality=90)
time.sleep(2.5); print(open(hp.B+r"\config\com.deter.forestoverlay.cfg",encoding="utf-8-sig").read().split("\nProfile = ")[-1].split("\n")[0]); hp.show()
