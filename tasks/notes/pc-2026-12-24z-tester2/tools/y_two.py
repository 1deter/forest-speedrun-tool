import sys
from PIL import Image
O="C:/ForestCopies/t73/shots/t816/"; T=sys.argv[1:]; S=Image.new("RGB",(1920,360*len(T)))
for j,t in enumerate(T):
    for i,k in enumerate(("on1","off","on2")): S.paste(Image.open(O+f"{t}_{k}.png").convert("RGB").resize((640,360)),(i*640,j*360))
S.save(O+"two.jpg",quality=88)
