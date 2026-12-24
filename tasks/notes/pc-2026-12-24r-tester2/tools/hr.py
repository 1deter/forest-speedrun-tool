"""hr.py: the same in the replay (I-1197)"""
from hc import *
if __name__=="__main__":
    dllP(); L=Tail(); sp,hx,hz,at=json.loads(open(BD+"/hc.json").read())
    R_("tab close","select "+sp,"tp 640 95.1 -660 0","wait .5"); watch(); n=[]
    for d,T in at: R_(*to(T+.004,"true"),"wait .5","shot cr_%d"%d,dump("cr_%d"%d)); n.append("cr_%d"%d)
    R_("call %s %s.ToggleReplayCamera"%(P,M),"wait .8"); shots(Path(BD),n); logs_(L); print(on_())
    from PIL import Image
    o=Image.new("RGB",(1200,840))
    for i,d in enumerate((5,9,30)):
        for j,k in enumerate(("c","cr")): 
            im=Image.open(BD+"/%s_%d.png"%(k,d)).convert("RGB"); w,h=im.size; o.paste(im.crop((w*7//24,h*2//9,w*17//24,h)).resize((400,420)),(i*400,j*420))
    o.save(BD+"/ccmp.jpg",quality=85)
