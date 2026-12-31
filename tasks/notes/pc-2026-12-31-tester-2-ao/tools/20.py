MGR="static:TheForest.Utils.Scene GreebleZonesManager._greebleZonesData"
def batch(l):
    o=[]
    for i in range(0,len(l),100): o+=vals(*l[i:i+100])
    return o
q=g.run("type GreebleZone all max=6000",timeout=120)[0]; hs=[h.group(1) for h in (re.match(r"\s*(#-?\d+)",l) for l in q.lines) if h]
on=[h for h,v in zip(hs,batch(["get %s GreebleZone.MpSync"%h for h in hs])) if v=="True"]
mid=batch(["get %s GreebleZone.Data.GZMid"%h for h in on]); own=batch(["get %s[%s].GZ"%(MGR,i) for i in mid]); sa=batch(["get %s[%s]._seed"%(MGR,i) for i in mid]); sb=batch(["get %s GreebleZone.Data._seed"%h for h in on])
good=[h for h,o,a,z in zip(on,own,sa,sb) if o.startswith(h+" ") and a==z]; show("zones",len(hs),"MpSync",len(on),"whose Data is the manager's own at its number",len(good)); show([z for z in zip(on,mid,own) if z[0] not in good][:5])
