import sys; sys.argv=["x"]
from z import *
A2="C:/ForestCopies/t70/dll/An3.dll"
def dl(): R("call static:System.Reflection.Assembly LoadFrom "+A2,"set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear")
def ls(r=60): return z("call static:An3 List %s"%r,show=False)[0]
def spawn(*k): 
    for a in k: z("call static:An3 Do _spawnanimal "+a)
K=("rabbit","deer","tortoise","boar","raccoon","squirrel")
def put(cx=650,cz=-693):
    """six in front of the body (north), six behind it, 14 to 26 m"""
    for sg_ in (1,-1):
        for i,k in enumerate(K): print("  ",z("call static:An3 Put %s %.1f %.1f"%(k,cx-10+4*i,cz+sg_*(14+2.4*i)),show=False)[0])
