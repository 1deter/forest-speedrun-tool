"""wood.py <tag>: one run at t35 wood: a stick or rock taken, a bush, a fern / sapling cut, one tree half chopped, one felled. Shots at each; the run's time of each shot; the wm lines"""
import b,sys,re,os,glob,json,quick,shutil,time
tag=sys.argv[1]; n=open("n.txt").read().strip(); P="call static:RD"+n; S="s-35a000000001"; R=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\runs"+"\\"+S; C="get BepInEx_Manager OverlayPlugin._host._modules[runtimer].Run.Recorder.Elapsed"
def q(L,t=40): return b.run("\n".join(L),t)
def near(ty,r=40):
    out=[]
    for x in q(["type %s %d"%(ty,r)])[0][1]:
        m=re.search(r"(#-?\d+)\s+(\S.*?)\s+\((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)",x)
        if m: out.append((m[1],m[2],*map(float,m.groups()[2:])))
    return out
q(["set static:Cheats GodMode true","set static:Cheats NoEnemies true","select "+S,"restart "+S,"waitidle 20","wait .6","axis Vertical 1 .9","wait 1"])
T={}; k=0; log=[]
def shot(note):
    global k; o=q(["wait .3","shot w%d"%k,C]); m=re.search(r"= (-?[\d.]+)",o[-2][1][0] if "__done" in " ".join(o[-1][1]) and len(o)>3 else o[2][1][0]); T["w%d"%k]=(float(m[1]) if m else -1,note); print("w%d"%k,T["w%d"%k],flush=True); k+=1
def stand(x,y,z,d=3): q(["tp %.2f %.2f %.2f 0 15"%(x,y+1.2,z-d),"wait .5"])
def do(ty,calls,flt=lambda n:True,d=3,skip=0):
    L=[t for t in near(ty) if flt(t[1])][skip:]
    if not L: print("none",ty); return None
    t=L[0]; print(ty,t); stand(*t[2:],d); shot("before "+t[1][-40:])
    for c in calls: 
        for l in q([c.replace("@",t[0]),"wait .4"])[0][1]:
            if "rror" in l: print(c,l[:160])
    shot("after "+t[1][-40:]); return t
if __name__=="__main__":
    pos=os.path.getsize(quick.LOG)
    do("PickUp",["call @ PickUp.Collect"],lambda n:"Stick" in n or "Rock" in n or "stick" in n)
    do("BushDamage",["call @ BushDamage.Hit 5"])
    do("CutBush2",["call @ CutBush2.Hit 8"])
    tr=do("TreeHealth",["call @ TreeHealth.Hit"],lambda n:"High" in n,5)
    c=[t for t in near("TreeCutChunk",12)]; print("chunks",len(c))
    if c: q(["call %s TreeCutChunk.Hit 2"%c[0][0],"wait .3"]); shot("notch")
    tr2=do("TreeHealth",["call @ TreeHealth.Hit"],lambda n:"High" in n,5,1)
    c=[t for t in near("TreeHealth",14) if "Cut" in t[1]]; print("cut models",c)
    if tr2 and c:
        c.sort(key=lambda t:abs(t[2]-tr2[2])+abs(t[4]-tr2[4]))
        q(["call %s TreeHealth.Hit"%c[0][0]]*4); shot("falling 1"); q(["wait .8"]); shot("falling 2"); q(["wait 3"]); shot("down")
    q(["tp 428 85 60 0","wait 1.5","shot wend","wait .3"])
    f=sorted(glob.glob(R+r"\*.run*"),key=os.path.getmtime)[-1]; json.dump({"T":T,"f":f},open("../out5/%s.json"%tag,"w")); print(f,os.path.getsize(f))
    for l in open(quick.LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines():
        if re.search(r"xception|\[Error|\[Warn|Replay |finished",l) and "Bridge" not in l: print("LOG",l[:240])
