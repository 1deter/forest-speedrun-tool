import sys; sys.argv[1:]=["b"]
from b23 import *
with Session("far",["LogHolder"]) as S:
    T=S.T; T.spread(); layout(T,{"h":"LogHolder"}); T.spot(); R=Rec(S,None); x,z,w=put(R,"h","LogHolder"); print(x,z)
    ih=near("ItemHolder",x,z,3)[0][0]; R.do("set %s ItemHolder.Items 5"%ih,"call %s ItemHolder.OnDeserialized"%ih); R.begin(); R.do(probe("Stand",x,z-7,0),"wait 1.2")
    for d in (50,72,80,90,60): R.do(probe("Stand",x,z-d,0),"wait 1.7"); R.look("d%d"%d,x,z,5)
    R.finish(); R.replay()
    from PIL import Image
    o=Image.new("RGB",(1200,5*280))
    for i,d in enumerate((50,60,72,80,90)):
        for j,p in enumerate(("run_","rep_")):
            im=Image.open(S.f/(p+"d%d.png"%d)).convert("RGB"); o.paste(im.crop((810,430,1110,570)).resize((600,280)),(j*600,i*280))
    o.save("C:/ForestCopies/t75/shots/far.jpg",quality=88); T.stop(); print(S.f)
