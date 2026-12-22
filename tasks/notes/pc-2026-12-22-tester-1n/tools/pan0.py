"""pan0.py: go to the CIE_LowerRoom panels, list them"""
from pt import *
RES(1920,1080); R(["set static:Cheats GodMode true","tp -1297 -179 1225","wait 4"]); print("at",P(),"cave",G("static:TheForest.Utils.LocalPlayer IsInCaves"))
print(R(["type BreakWoodSimple 25"])[:3500]); S("pan0",w=960)
