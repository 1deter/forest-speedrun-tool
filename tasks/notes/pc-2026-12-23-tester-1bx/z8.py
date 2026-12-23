exec(open("z7.py").read())
def told(): return [l.rstrip("\n").split("\t")[10] for l in open(r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\speedrun-sent.txt",encoding="utf-8") if "standin1\t" in l]
def vis(): return R(["get BepInEx_Manager OverlayPlugin._host._ctx.Notice.Count"])[-120:]
