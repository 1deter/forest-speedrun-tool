import collections
def batch(l):
    o=[]
    for i in range(0,len(l),100): o+=vals(*l[i:i+100])
    return o
q=g.run("type GreebleZone all max=6000",timeout=120)[0]; z=[(h.group(1),h.group(2)) for h in (re.match(r"\s*(#-?\d+)\s+(\S.*?)  ",l) for l in q.lines) if h]
sy=batch(["get %s GreebleZone.MpSync"%h for h,_ in z]); mid=batch(["get %s GreebleZone.Data.GZMid"%h for h,_ in z])
c=collections.Counter(((s_=="True"),("0" if i=="0" else "null" if "ERR" in i or i=="null" else "own number")) for s_,i in zip(sy,mid)); show(dict(c))
n=collections.Counter((re.sub(r"[ (]*\d+\)?$","",w.split("/")[-1]),"none" if i=="0" else "has") for (h,w),s_,i in zip(z,sy,mid) if s_=="True"); show(dict(n))
k=keep(); show({a:vals("get %s GreebleZone.Data.GZMid"%k[a])[0] for a in ("case","flare","b","c")})
