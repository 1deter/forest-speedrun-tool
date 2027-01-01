S=r.shared("side_by_side"); x=r.shared("replays"); BB=r.shared("buildings"); F=x.first(r)
def rx(pat,l): 
    q=re.search(pat,"\n".join(l)); return q.group(1) if q else None
def ids(names,n=320):
    o={}
    for i,b_ in enumerate(g.run(*["get static:TheForest.Items.ItemDatabase Items[%d]._name"%i for i in range(n)],errors_ok=True)):
        v=(S.value(b_) or "").strip('"') if not b_.error else ""
        if re.search(names,v,re.I): o[i]=v
    return {v:S.value(g.run("get static:TheForest.Items.ItemDatabase Items[%d]._id"%i)[0]) for i,v in o.items()}
def thrower():
    """(root, anim events, holder) of the nearest multi-thrower"""
    near=lambda k:(S.nearest(r,k,80) or [(None,None)])[0][0]
    return near("MultiThrowerBuilt"),near("rockThrowerAnimEvents"),near("MultiThrowerItemHolder")
def raw(sid):
    import gzip
    p=x.files(r).runs(sid)[-1]; d=open(str(p),"rb").read(); return (gzip.decompress(d) if d[:2]==b"\x1f\x8b" else d).decode("utf-8","replace").splitlines()
