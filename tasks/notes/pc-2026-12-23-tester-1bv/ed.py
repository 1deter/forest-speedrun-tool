from sb import *
F=C_=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\speedrun-sent.txt"
def told():
    l=[x for x in open(F,encoding="utf-8") if "\tstandin12\t" in x][0].rstrip("\n").split("\t"); return l[3],l[10]
