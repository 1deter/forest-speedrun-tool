from q01 import *
def pages(a,tag):
    RES(*a); s=a[1]/1080.; crop=(int(30*s),int(60*s),int(460*s),int(760*s)); out=[]
    def sh(n): 
        S(n,crop,1300,.1); im=Image.open(SH+"/%s.jpg"%n); im.resize((430,700)).save(SH+"/%s.jpg"%n,quality=92) if s<1.3 else im.resize((573,933)).save(SH+"/%s.jpg"%n,quality=92); out.append(n)
    pt(900*s,600*s); sh("h_%s_0"%tag)
    for i,y in ((1,153),(3,233),(4,273)):
        click(250*s,y*s); time.sleep(.45); pt(900*s,600*s); sh("h_%s_%d"%(tag,i)); key("01"); time.sleep(.4)
    return out
o=pages((2560,1440),"1440"); from sheet2 import grid; grid(o,"H1440",4,500)
o=pages((1366,768),"768"); grid(o,"H768",4,430)
