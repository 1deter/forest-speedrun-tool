"""values of a book link's renderers, live and in the replay's copy"""
import re
HD=re.compile(r"#-?\d+")
class K:
    def __init__(k,r,s,e): k.g=r.g; k.s=s
    def v(k,*q):
        o=[]
        for b in k.g.run(*q,errors_ok=True): o.append("ERR" if b.error else str(k.s.value(b)) if not b.lines[0].startswith("GetChild") else " ".join(b.lines))
        return o
    def h(k,t): m=HD.search(t or ""); return m.group(0) if m else None
    def up(k,h):
        """[(handle,name,sibling index)] from the thing itself up to the root"""
        o=[]
        while h:
            n,i,p=k.v("get %s GameObject.name"%h,"call %s Transform.GetSiblingIndex"%h,"get %s Transform.parent"%h); m=re.findall(r"-?\d+",i); o.append((h,n,int(m[-1]) if m else -1)); h=k.h(p)
        return o
    def child(k,h,i): 
        b=k.g.run("call %s Transform.GetChild %d"%(h,i),errors_ok=True)[0]
        return None if b.error else k.h(" ".join(b.lines).split("->",1)[-1])
    def tree(k,h,d=4):
        o=[h]; n=int((k.v("get %s Transform.childCount"%h)[0] or "0").split()[0]) if d else 0
        for i in range(min(n,20)):
            c=k.child(h,i)
            if c: o+=k.tree(c,d-1)
        return o
    def rend(k,h,out,rel):
        on=k.v("get %s Renderer.enabled"%h)[0]
        if on!="True": return
        a=k.v("get %s GameObject.name"%h,"get %s GameObject.activeInHierarchy"%h,"get %s MeshFilter.sharedMesh.name"%h,"get %s Transform.localPosition"%h,"get %s Transform.localScale"%h,"get %s Renderer.sortingOrder"%h,"get %s Renderer.sharedMaterials.Length"%h)
        out("  %s '%s' active %s | mesh %s | pos %s | scale %s | order %s | materials %s"%(rel,a[0],a[1],a[2],a[3],a[4],a[5],a[6]))
        for i in range(int(a[6]) if a[6].isdigit() else 1): out("      [%d] "%i+k.mat("%s Renderer.sharedMaterials[%d]"%(h,i)))
    def mat(k,w):
        a=k.v("get %s.name"%w,"call %s.GetInstanceID"%w,"get %s.shader.name"%w,"get %s.renderQueue"%w,"get %s.mainTexture.name"%w)
        o="%s | id %s | %s | queue %s | tex %s"%tuple(re.sub(r".*(done|->|returned|\)): ?","",x)[-60:] for x in a)
        for c in ("_Color","_TintColor","_EmissionColor"):
            if "True" in k.v("call %s.HasProperty %s"%(w,c))[0]: o+=" | %s %s"%(c,k.v("call %s.GetColor %s"%(w,c))[0][-44:])
        return o
    def link(k,h,out,tag,live=True,up=2):
        out("== "+tag)
        for i,z in enumerate(k.tree(h,4)): k.rend(z,out,"link" if i==0 else "under")
        for z,n,_ in k.up(h)[1:1+up]: k.rend(z,out,"above")
        if live:
            out("  fields: "+" | ".join("%s %s"%(f,v) for f,v in zip(("TargetRenderer","HighlightMaterial","MyMat","MyMatPropertyBlock","SwitchColor","HasMouseOver","SelfOvered","Highlighted"),k.v(*["get %s SelectPageNumber.%s"%(h,f) for f in ("TargetRenderer","HighlightMaterial","MyMat","MyMatPropertyBlock","SwitchColor","HasMouseOver","SelfOvered","Highlighted")]))))
            out("  MyMat: "+k.mat("%s SelectPageNumber.MyMat"%h))
