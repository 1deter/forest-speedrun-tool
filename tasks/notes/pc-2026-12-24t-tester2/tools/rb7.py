"""T-2292 7: the ends in the middle of the fire"""
import sys; sys.argv=["fa","x"]
from fa import *; from bur import B; import z as Z
OU="C:/ForestCopies/t70/out"
def look(tag):
    B("Near %s/n_%s.txt 729 -664 25"%(OU,tag)); l=[x.split() for x in open(OU+"/n_%s.txt"%tag)]
    k=[(a[2][:14],a[4],a[a.index("burns")+1],a[a.index("dark")+1]) for a in l]
    B("Rec %s/n_one.txt 729 -664 40 0.05"%OU); time.sleep(.3); B("Stop"); w=open(OU+"/n_one.txt").read().splitlines()[-1].split()
    print(tag,len(k),"plants, burning",sum(x[2]=="True" for x in k),"dark",[x for x in k if float(x[3])>0],"flames",[x for x in w if re.match(r"F.*(ire|moke)",x)][:6],flush=True)
def snap1(n): R_("shot "+n); shots(OUT,[n]); import shutil; shutil.move(str(OUT/(n+".png")),OU+"/"+n+".png")
def until(x):
    e=time.time()+15
    while Z.T()<x and time.time()<e: time.sleep(.03)
L=Tail()
if Z.on(): Z.esc(); time.sleep(1.5)
look("full"); R_("tab close","capture b6-src","waitidle 30",timeout=60)
Z.watch(); Z.seek(17.5); Z.play(); until(20); snap1("s7a"); Z.esc(); time.sleep(1.2); look("esc"); snap1("s7b")
Z.watch(); Z.seek(7.5); Z.play(); until(10.6); look("smoke"); Z.seek(3); time.sleep(.6); look("back3"); snap1("s7c"); Z.seek(1); time.sleep(.4); look("back1"); Z.seek(20); time.sleep(.8); look("mid"); Z.seek(45);time.sleep(1); Z.seek(16.5); time.sleep(.8); look("again")
until(20); m=t.log.mark(); R_("restore b6-src","waitidle 30","wait 1",timeout=60); print("on",Z.on()); look("quickload"); snap1("s7d")
Z.sheet(["s7a","s7b","s7c","s7d"],"s7.jpg",640,2); logs2(L)
