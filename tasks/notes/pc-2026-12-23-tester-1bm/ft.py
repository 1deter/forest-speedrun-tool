"""ft.py <tag>: a run on zzb1 standing still, no enemies: frame ms, 5 windows of 7 s"""
from pt import *
import statistics as s
R(["set static:Cheats GodMode true","set static:Cheats NoEnemies true","set static:TheForestAtmosphere Instance.TimeOfDay 60","select zzb1","restart zzb1","wait 1.5"]); key("11",.2); time.sleep(4); v=[ftime(7) for _ in range(5)]
print(sys.argv[1],"standing still, ms:",v,"median %.3f"%s.median(v),"recorder",G("BepInEx_Manager OverlayPlugin._host._modules[runtimer].Run.Recorder.State")); R(["tp 900 90 900","wait 1.5"])
