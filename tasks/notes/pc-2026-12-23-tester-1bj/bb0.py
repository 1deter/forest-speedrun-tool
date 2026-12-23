from lt import *
CR="static:TheForest.Utils.LocalPlayer Create."
def cs(r=30): return re.findall(r"^(#-?\d+)\s+(\S.*?)\s+\((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)\s+([\d.]+) m",R(["type Craft_Structure %s"%r]),re.M)
def objs(ty,r=30): return re.findall(r"^(#-?\d+)\s+(\S.*?)\s+\((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)\s+([\d.]+) m",R(["type %s %s"%(ty,r)]),re.M)
def place(kind,tp=None,build=False):
    old={c[0] for c in cs(60)}
    if tp: R(["tp "+tp,"wait .8"])
    R(["call %sCreateBuilding %s"%(CR,kind),"wait .7","press Build","wait .8"])
    n=[c for c in cs(60) if c[0] not in old]; print(kind,n)
    if build and n: print(R(["call %s Craft_Structure.Build"%n[0][0],"wait .8"])[-160:].split("\n")[0])
    return n
