from q0 import *
def bottom(a,tag,marks=(.917,.676),views=2):
    s=a[1]/1080.; L,d=track(); x1=d[0]-14*s; y=1018*s; out=[]
    for v in range(views):
        for m in marks:
            pt(L+(x1-L)*m,y); time.sleep(.3); n="b_%s_%d_%d"%(tag,v,int(m*100)); top=int(a[1]*.68)
            S(n,(0,top,a[0],a[1]),a[0],.05); b=nums(G(I+"_blockRect"))
            im=Image.open(SH+"/%s.jpg"%n); ImageDraw.Draw(im).rectangle([b[0]*s,b[1]*s-top,(b[0]+b[2])*s,(b[1]+b[3])*s-top],outline="cyan"); 
            if im.width>1300: im=im.resize((1300,im.height*1300//im.width))
            im.save(SH+"/%s.jpg"%n,quality=88); out.append(n)
        key(SC["v"]); time.sleep(.5)
    return out
def col(ns,out,cols=2):
    from sheet2 import grid
    w=max(Image.open(SH+"/%s.jpg"%n).width for n in ns); grid(ns,out,cols,min(w,1000))
if __name__=="__main__":
    a=(2560,1440); RES(*a); col(bottom(a,"1440"),"B1440")
    a=(1440,1080); RES(*a); col(bottom(a,"43"),"B43")
    a=(1024,768); RES(*a); col(bottom(a,"768"),"B768")
