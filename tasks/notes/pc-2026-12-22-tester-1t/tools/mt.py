"""mt.py: a real MultiThrowerProjectile (the thrower's own prefab, the game's InitProjectile) with item 29 or 175; run on zzbm"""
from z import *
B="static:TheForest.Utils.Prefabs Instance.Constructions._blueprints"
def pref():
    t=R(["get %s[%d]._type"%(B,i) for i in range(129)]); i=re.findall(r"_type = (\S+)",t).index("RockThrower")
    h=re.search(r"(#-?\d+)",R(["get %s[%d]._builtPrefab"%(B,i)]).split("=")[-1]).group(1); return h
def inst(h):
    t=R(["call static:UnityEngine.Object Instantiate %s"%h]); m=re.search(r"returned (#-?\d+)",t); 
    if not m: print(t[-900:])
    return m.group(1)
if __name__=="__main__":
    h=pref(); print("built",h); t=R(["inspect %s 4"%h]); print(t[:2500])
