from rk2 import *
# 6.7: the free timer by bound keys
for a,k in (("free.startStop","F6"),("free.split","F8"),("free.undoSplit","E")): bind(a,k)
front(); R("release all","tab close","select s-5fb9662ec613","go s-5fb9662ec613","waitidle 10"); m=mark()
try:
    for n,k in (("start","F6"),("split","F8"),("split2","F8"),("undo","E"),("split3","F8"),("stop","F6")):
        keys([(0,k,1),(.06,k,0)]); time.sleep(.8); R("shot t_"+n); print(n)
finally:
    up()
    for a in ("free.startStop","free.split","free.undoSplit"): bind(a,"None")
nn=("start","split","split2","undo","split3","stop"); shot(*["t_"+n for n in nn])
from PIL import Image
o=Image.new('RGB',(1500,700))
for i,n in enumerate(nn): im=Image.open(O+'/t_%s.png'%n).convert('RGB'); o.paste(im.crop((im.width-500,0,im.width,350)),((i%3)*500,(i//3)*350))
o.save(O+'/timer.jpg',quality=85); since(m,"xception|imer")
