# from a fresh load: what stands at the skull's place, by its full path and its own parts
e2e.to_title(r.context()); e2e.load_slot(r.context(), e2e.SLOT)
r.cheats(GodMode=True, NoEnemies=True)
g.run("tp 41.6 82.6 669.5 270", "wait 4")
import re
seen = []
for kind in ("BreakWoodSimple", "BreakCrate", "SkullOnStake", "Head03", "effigy", "Effigy", "Skull", "skull", "C1_PROPS", "EffigyArchitect", "BreakObject", "breakEffigy"):
    b("find %s 6" % kind)
b("type MeshFilter 5 all max=60")
