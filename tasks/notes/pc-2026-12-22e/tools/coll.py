"""coll.py <min size>: colliders of the Views collider view's own list (DebugDrawBehaviour._found), big ones in full."""
import sys,re,b
D="BepInEx_Manager OverlayPlugin._host._modules[debugview]._draw."
def num(s): return [float(x) for x in re.findall(r"-?\d+\.?\d*(?:E[+-]?\d+)?",s.split("=",1)[1])]
def ask(paths,t="static"):
    r=[]
    for i in range(0,len(paths),1200):
        for c,l in b.run("\n".join(paths[i:i+1200]),50): 
            if not c.startswith("echo"): r.append((l or ["?"])[0])
    return r
n=int(num(ask(["get "+D+"_found.Count"])[0])[0]); print("colliders within the radius:",n)
sz=ask(["get %s_found[%d].bounds.size"%(D,i) for i in range(n)])
big=sorted([(max(num(s)[:3]),i) for i,s in enumerate(sz) if "=" in s and max(num(s)[:3])>float(sys.argv[1])],reverse=True)
F=["name","gameObject.scene.name","gameObject.layer","bounds.center","bounds.size","isTrigger","enabled","sharedMesh.name","sharedMesh.vertexCount","convex"]+["transform"+".parent"*k+".name" for k in range(1,7)]
A=ask(["get %s_found[%d].%s"%(D,i,f) for s,i in big for f in F]+["get %s_found[%d]"%(D,i) for s,i in big])
print("over the size:",len(big))
for k,(s,i) in enumerate(big):
    v=[x.split(" = ",1)[1].split("  (")[0].strip('"') if " = " in x else "-" for x in A[k*len(F):(k+1)*len(F)]]
    p="/".join(reversed([x for x in v[10:] if x not in("-","null")]))
    kind=re.findall(r"\((\w+Collider)\)",A[len(big)*len(F)+k])
    print("%.0f m | %s/%s | scene %s | layer %s | %s | centre %s | size %s | mesh %s, %s verts, convex %s | trig %s on %s"%(s,p,v[0],v[1],v[2],(kind or ["?"])[0],v[3],v[4],v[7],v[8],v[9],v[5],v[6]))
