"""prep.py: god mode, no enemies, day, fed"""
import b
b.show(b.run("""set static:Cheats GodMode true
set static:Cheats NoEnemies true
call static:TheForest.Utils.Scene MutantControler.StartCoroutine removeAllEnemies
set static:TheForest.Utils.LocalPlayer Stats.Fullness 1
set static:TheForest.Utils.LocalPlayer Stats.Energy 100
set static:TheForest.Utils.LocalPlayer Stats.Thirst 0
set static:TheForestAtmosphere Instance.TimeOfDay 30""",30)[:1])
