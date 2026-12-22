"""fp view: seek to just before each blast, play 2.6 s with grabs"""
from bw import *
p=won(); R(["call %s.SetView FirstPerson"%PR,"wait .4"])
def seek(t): v=float(G(CK+".T")); R(["call %s.Seek %.3f"%(CK,t-v)])
print("roots now",len(re.findall("ForestOverlay_(?:Prop|Blast)_",R(["roots"]))))
g=Grab(); segs=[]
for t0,d in ((.7,1.6),(3.7,2.6),(9.2,2.6),(30.3,1.5),(33.1,3)):
    R(["set %s.Paused true"%CK]); seek(t0); time.sleep(.3); R(["set %s.Paused false"%CK]); v,t=clk(); segs.append((t,t-v,d)); time.sleep(d-.1)
g.stop=True; g.th.join(); d=r"..\fr\fp"; os.makedirs(d,exist_ok=True)
for f in os.listdir(d): os.remove(os.path.join(d,f))
for t,off,dd in segs:
    for a,im in g.F:
        if t<a<t+dd: im.save(r"%s\%07.3f.jpg"%(d,a-off),quality=88)
key(ESC); time.sleep(1); print("roots after",re.findall("ForestOverlay_(?:Prop|Blast|Arms)[^ ]*",R(["roots"])),re.findall(r" = (.*?)  ",R(STATE))); print("\n".join(x[:200] for x in log(p,"off -|xception|rror")))
