import re
H=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\hud"
b=open(H+r"\Two.txt","rb").read().decode("utf-8")
b=re.sub(r"(@Splits.Look = )\S+",r"\1Transparent",b); b=re.sub(r"(@Splits.PanelOpacity = )\S+",r"\g<1>0.5",b)
open(H+r"\Two.txt","wb").write(b.encode())
