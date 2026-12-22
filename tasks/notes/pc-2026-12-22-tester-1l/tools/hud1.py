import re
H=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\hud"
b=open(H+r"\Default.txt","rb").read().decode("utf-8"); print(re.findall(r"@Splits\.(?:Look|\w*Opacity) = \S*",b))
b=re.sub(r"(@Splits.Look = )\S+",r"\1Transparent",b); b=re.sub(r"(@Splits.PanelOpacity = )\S+",r"\g<1>0.5",b); b=re.sub(r"@Splits.CompactOpacity = \S*\r?\n","",b)
open(H+r"\Two.txt","wb").write(b.encode())
