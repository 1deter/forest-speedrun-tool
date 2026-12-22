import sys
from PIL import Image
B=r'C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\bridge'
n=sys.argv[1:];W,H=(700,455);c=min(3,len(n));r=(len(n)+c-1)//c
o=Image.new('RGB',(W*c,H*r))
for k,x in enumerate(n): o.paste(Image.open(B+'\\'+x+'.png').convert('RGB').resize((W,H)),(W*(k%c),H*(k//c)))
o.save('../s.jpg',quality=72)
