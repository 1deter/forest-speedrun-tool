from h import *
from hv2 import pt
from PIL import Image
def H(name,spots,box,rest=(960,1000)):
    """rest + each hover, cropped to box and stacked"""
    ims=[]
    for i,(x,y) in enumerate([rest]+spots): pt(x,y); time.sleep(.25); S("%s%d"%(name,i),box,2000); ims.append(Image.open(SH+"/%s%d.jpg"%(name,i)))
    o=Image.new("RGB",(ims[0].width,sum(m.height for m in ims))); y=0
    for m in ims: o.paste(m,(0,y)); y+=m.height
    o.save(SH+"/"+name+".jpg",quality=88)
