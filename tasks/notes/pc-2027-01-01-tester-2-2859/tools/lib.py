# the fires: lists of what is drawn near one, and the run file's own lines of its flames
import gzip
FL="Fire_|Flame|Smoke"
def flames(p): return sorted(l[3][:16]+" "+l[-1].strip()[:14] for l in (q.split("|") for q in open(str(p),encoding="utf-8")) if len(l)>8 and re.search(FL,l[3]))
def raw(sid):
    p=S.lib(r).files(r).runs(sid)[-1]; d=open(str(p),"rb").read(); return (gzip.decompress(d) if d[:2]==b"\x1f\x8b" else d).decode("utf-8","replace").splitlines()
def pair(sid,key="FlamesAll"):
    ls=raw(sid); o=[]
    for l in ls:
        if l.startswith("wp|") and key in l:
            i=l.split("|")[1]; o.append((l[:110],[q for q in ls if q.startswith("wk|%s|"%i)][:3]))
    return o
def look(A,tag,ts,pics=()):
    o={}
    for n,t in ts:
        to=r.folder/("%s-%s.txt"%(tag,n)); g.run(*S.stand(r,t),BB.probe("Drawn",*A,12,to)); o[n]=flames(to)
        if n in pics: r.shot("%s-%s"%(tag,n))
        show(tag,n,"t=%.2f"%t,len(o[n]),o[n][:4])
    return o
def see(n,A,sid):
    def act(r,out):
        S.moment(r,out,n); to=r.folder/("run-%s-%s.txt"%(sid,n)); q=g.run(S.elapsed(r),BB.probe("Drawn",*A,12,to)); out.setdefault("lists",{})[n]={"t":S.number(q[0]),"at":A+(12,)}; show(sid,n,"run",len(flames(to)))
    return act
def fire(k,wait,A=(625.0,-702.0)):
    sid="e2e-58-f%d"%k; BB.clean(r)
    def ready(r): BB.must(r,"Fire",*A); return M.to_start(r)
    acts=[(1.5,lambda r,out:g.run(*BB.look_at(A[0],A[1]-2.1,back=2.2),*S.tilt(35),"wait 0.5"),None),(0,see("u1",A,sid),None),(0,("wait %.3f"%wait,),None),(0,lambda r,out:(out.__setitem__("t0",S.number(g.run(S.elapsed(r))[0])),BB.light(r,*A),g.run("wait 1.5")),None),(0,see("lit",A,sid),None)]
    return sid,S.film(r,sid,acts,state={"hands":True,"prepare":ready})
