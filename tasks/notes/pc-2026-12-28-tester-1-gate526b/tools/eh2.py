exec(open("C:/ForestCopies/t97/rr.py").read())
H=r.shared("edit_hud"); Q=r.shared("practice_page"); ims=[]
try:
    for pg in ("list","timer"):
        H.to(r,pg); f=Q.frame(r,"hud-"+pg); caps=[(a[0].text,[round(v) for v in a[0].ink],round(a[0].alpha,2)) for a in f.texts() if a[0].text.strip() and a[0].text==a[0].text.upper() and re.search("[A-Z]{3}",a[0].text)]
        print(pg,caps)
        for w,b,al in caps:
            if al>.5 or b[2]<20: continue
            r.real("hover",.2,b[0]+b[2]//2,b[1]+b[3]//2); time.sleep(.7); f2=Q.frame(r,"hud-h")
            old={(a[0].text) for a in f.texts()}; new=[(a[0].text,[round(v) for v in a[0].ink]) for a in f2.texts() if a[0].text not in old]
            if not new: print("  ",w,"no hint"); continue
            x,y,ww,h=new[0][1]; cov=[(a[0].text,[round(v) for v in a[0].ink]) for a in f.texts() if a[0].ink[0]<x+ww+10 and a[0].ink[0]+a[0].ink[2]>x-10 and a[0].ink[1]<y+h+6 and a[0].ink[1]+a[0].ink[3]>y-6]
            print("  ",w,b,"hint",new[0],"over:",cov); im=Image.open(FO/(r.shot("eh%d"%len(ims))+".png")).convert("RGB"); cx=max(0,min(1920-800,x-300)); cy=max(0,min(1080-240,y-120)); ims.append(im.crop((cx,cy,cx+800,cy+240)))
finally: H.close(r); run("tab close")
s=Image.new("RGB",(800,248*max(1,len(ims))),"red"); [s.paste(m,(0,i*248)) for i,m in enumerate(ims[:5])]; s.save("C:/ForestCopies/t97/out/hud-hints.jpg",quality=85)
