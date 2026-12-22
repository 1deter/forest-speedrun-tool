from p7f import *
print("launch on Two: P",f("_panelOpacity"),"C",f("_compactOpacity"),f("_lookCfg")); print([l[:200] for l in open(q.LOG,encoding="utf-8",errors="replace") if "HUD profile" in l or "Transparent" in l])
b=open(os.path.join(os.path.dirname(q.DIR),"hud","Two.txt"),encoding="utf-8").read(); print("file",re.findall(r"@Splits\.(?:Look|\w*Opacity) = \S*",b))
