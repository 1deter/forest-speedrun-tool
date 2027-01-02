def bsheet(names,out,f=.14,w=560):
    a=[Image.open(r.folder/(n+".png")).convert("RGB") for n in names]; W0,H0=a[0].size; h=int(w*H0/W0)
    o=Image.new("RGB",(w*2,h*((len(a)+1)//2))); [o.paste(i.crop((int(W0*(.5-f)),int(H0*(.5-f)),int(W0*(.5+f)),int(H0*(.5+f)))).resize((w,h),Image.LANCZOS),(k%2*w,k//2*h)) for k,i in enumerate(a)]; o.save("C:/ForestCopies/s29-%s.jpg"%out,quality=88)
bsheet(["run-air0","run-down0"],"b0")
