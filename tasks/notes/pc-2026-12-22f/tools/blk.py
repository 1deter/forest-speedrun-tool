"""blk.py info | proof <pfx> <x,y,z pitch yaw>...: the Cave_Blockers meshes, read / switched off and back at freecam poses"""
import sys,re; sys.path.insert(0,sys.argv[1]); import b
N="Cave1_Blocking Cave2_Blocking Cave3_Blocking Cave4_Blocking Cave5_Blocking Cave6_Blocking Cave7_Blocking Cave_HC_Blocking CaveSnow_Blocking CaveWest_Blocker CaveJunk_Blocking CaveEast_Blocker".split()
T=["Cave_Blockers/"+n for n in N]
off=["set %s MeshRenderer.enabled false"%t for t in T]; on=[x.replace("false","true") for x in off]
if sys.argv[2]=="info":
    F=["enabled","shadowCastingMode","receiveShadows","sharedMaterial.name","sharedMaterial.shader.name","sharedMaterial.color","bounds.center","bounds.size"]
    r=b.run("\n".join("get %s %s"%(t,f) for t in T for f in ["MeshRenderer."+f for f in F]+["MeshFilter.sharedMesh.name","MeshFilter.sharedMesh.vertexCount"]),40)
    v=[re.sub(r"\s+\(\w+\)$","",(x or["?"])[0].split(" = ",1)[-1]) for c,x in r if c.startswith("get")]
    for i,n in enumerate(N): print(n,"|",*v[i*10:i*10+10],sep=" ; ")
else:
    p="call BepInEx_Manager OverlayPlugin._host._modules[debugview]._freeCam.Place "; L=[]
    for i,a in enumerate(sys.argv[4:]): 
        q=[] if a=="-" else [p+a]
        L+=q+["wait 0.4","shot %s%da"%(sys.argv[3],i)]+off+["wait 0.3","shot %s%db"%(sys.argv[3],i)]+on
    e=[x for c,x in b.run("\n".join(L),80) if x and "error" in x[0]]; print("errors:",e[:3])
