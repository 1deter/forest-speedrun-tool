import sys
from PIL import Image,ImageStat
B=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\bridge"
for n in sys.argv[1:]:
    i=Image.open(B+"\\"+n+".png").convert("L").crop((0,60,1600,780)); print("%-22s mean %6.2f max-decile %s"%(n,ImageStat.Stat(i).mean[0],sorted(i.resize((160,72)).getdata())[-1152]))
