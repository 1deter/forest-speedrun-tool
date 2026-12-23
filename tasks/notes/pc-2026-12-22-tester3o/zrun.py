"""zrun.py <walk|sprint> ids..: from each spot walks forward 3 s; per frame state and place; prints start / split / finish places"""
import b,sys,re
P="BepInEx_Manager OverlayPlugin._host._modules[practicerun]._timer.Run.Recorder"
def go(i,how,secs=2.2,pre=()):
    L=["restart "+i,"waitidle 20","wait .5"]+list(pre)+(["hold Run 3"] if how=="sprint" else [])+["axis Vertical 1 %s"%secs]
    for _ in range(int(secs*60/2.6)): L+=["get player Transform.position","get %s.State"%P]+(["get %s.Sequence.Next"%P.replace(".Recorder","")] if i=="zt-cp" else [])
    L+=["axis Vertical off","release all","wait .2"]
    pos=None; last=None; out=[]; end=None
    for c,r in b.run("\n".join(L),40):
        t=" ".join(r); m=re.search(r"= (.*?)  \(",t)
        if not c.startswith("get "): 
            if "rror" in t: out.append(t[:160])
            continue
        v=m[1] if m else "?"
        if "Transform" in c: pos=v
        else:
            k=c.split(".")[-1]
            if last is None: last={}
            if k in last and last[k]!=v: out.append("%s %s->%s at %s"%(k,last[k],v,pos))
            last[k]=v
    return out,pos
if __name__=="__main__":
    for i in sys.argv[2:]:
        o,p=go(i,sys.argv[1],float(__import__("os").environ.get("SECS","1.0")),[x for x in __import__("os").environ.get("PRE","").split(";") if x]); print(i,sys.argv[1],"|"," ; ".join(o),"| last",p,flush=True)
