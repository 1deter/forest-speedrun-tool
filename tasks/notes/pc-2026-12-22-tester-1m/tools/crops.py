import sys
from PIL import Image
ns=sys.argv[2:]; s=Image.new("RGB",(len(ns)*430,400))
for i,n in enumerate(ns): s.paste(Image.open("../shots/%s.jpg"%n).crop((0,0,425,400)),(i*430,0))
s.save("../shots/%s.jpg"%sys.argv[1])
