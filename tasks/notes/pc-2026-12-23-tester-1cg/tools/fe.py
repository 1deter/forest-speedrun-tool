from hf import *
H("fe",[(720,696),(1250,696)],(580,660,1340,740))
click(720,696); time.sleep(.3); S("fe_all",None,1920); key(ENT); time.sleep(.6); S("fe_cont",None,1920)
R(["tab close","select s-28a000000008","restart s-28a000000008","waitidle 20","wait .5"]); S("fr3",None,1920)
R(["restart s-28a000000008","waitidle 20","axis Vertical 1 .6","wait 1.5"]); S("fr4",None,1920)
from sheet2 import grid
grid(["fe_all","fe_cont","fr3","fr4"],"fe2",2,900)
a=Image.open(SH+"/fe.jpg"); b=Image.open(SH+"/fe2.jpg"); o=Image.new("RGB",(b.width,a.height+b.height)); o.paste(a,(0,0)); o.paste(b,(0,a.height)); o.save(SH+"/fe3.jpg",quality=86)
