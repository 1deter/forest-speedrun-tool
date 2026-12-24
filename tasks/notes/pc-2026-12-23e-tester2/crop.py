from setg import *
def cr(out,rows,w):
    """rows: [(label,[(file,box)])]"""
    R_=[]
    for lab,fs in rows:
        ims=[]
        for f,b in fs:
            m=Image.open(BR+"\\%s.png"%f).convert("RGB").crop(b); m=m.resize((w,m.height*w//m.width)); ImageDraw.Draw(m).text((4,4),lab+" "+f,fill="yellow",stroke_width=2,stroke_fill="black"); ims.append(m)
        R_.append(ims)
    W=max(len(r) for r in R_)*w; H=sum(max(i.height for i in r) for r in R_); o=Image.new("RGB",(W,H)); y=0
    for r in R_:
        for k,i in enumerate(r): o.paste(i,(k*w,y))
        y+=max(i.height for i in r)
    o.save("../out/%s.jpg"%out,quality=82); print(o.size)
fb=(740,540,1260,1080); bb=(400,430,1400,800)
cr("c_food",[(n,[("kf_%s%d"%(s,k),fb) for k in(1,2,3,4)]) for n,s in(("RUN","l"),("REP","v"))],420)
cr("c_bp",[(n,[("kf_%s%d"%(s,k),bb) for k in(6,7)]) for n,s in(("RUN","l"),("REP live","w"),("REP reload","v"))],700)
rb=(560,700,1700,1080); ab=(560,250,1400,1000); db=(700,150,1500,1000); bk=(400,800,1900,1080)
cr("c_rack",[(n,[("kr_%s%d"%(s,k),bk) for k in(0,2,4)]) for n,s in(("RUN","l"),("REP","v"))],640)
cr("c_arm",[(n,[("kr_%s%d"%(s,k),b) for k,b in((5,ab),(6,ab),(7,ab),(11,db),(12,db))]) for n,s in(("RUN","l"),("REP live","w"),("REP reload","v"))],380)
gb=(300,400,1700,1000)
cr("c_gard",[(n,[("kr_%s%d"%(s,k),gb) for k in(13,14,15)]) for n,s in(("RUN","l"),("REP live","w"),("REP reload","v"))],640)
