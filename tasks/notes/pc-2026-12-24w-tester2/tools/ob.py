import sys; ARG=sys.argv[1:]; sys.argv=["x","none"]
from lib import *
D="C:/ForestCopies/t72/"
def R(*l,**k): return G.run(*l,errors_ok=True,**k)
def dlls():
    R("call static:System.Reflection.Assembly LoadFrom "+D+"go/out/Go1.dll","call static:System.Reflection.Assembly LoadFrom C:/ForestCopies/t70/probe/out/Fp4.dll","set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear")
def show(bs):
    for b in bs:
        if b.error or (b.lines and "BuildProbe" in b.cmd): print("  ",b.cmd.split("BuildProbe")[-1][:40],"|",(b.error or said(b))[:200],flush=True)
def put(kind,x,z,half,back,build=None,rad=0,bx=None):
    show(R(probe("Stand",x,z-back,0),"wait .6",probe("Make",kind),"wait .5",probe("Aim",x,z,half),"wait .2",probe("Place"),probe("Stand",x,z-back,0),"wait 1.2"))
    if build: show(R(probe("Build",bx if bx is not None else x,z,rad),"wait 1.2"))
def sheet(names,cols=3,out="s.jpg"):
    from PIL import Image
    shots(Path(D+"shots"),names); S=Image.new("RGB",(640*cols,360*((len(names)+cols-1)//cols)))
    for i,n in enumerate(names): S.paste(Image.open(D+"shots/%s.png"%n).convert("RGB").resize((640,360)),(i%cols*640,i//cols*360))
    S.save(D+"shots/"+out,quality=82)
CX,CZ=650,-693
def houses(tag=""):
    put("LeafShelter",CX-14,CZ,4,7,True,4); R("shot b1"+tag)
    put("WallEx",CX+8,CZ+4,8,9,True,2.2,CX+8-6); R("shot b2"+tag)
    put("Floor",CX,CZ+26,11,18,True,9); R("shot b3"+tag)
