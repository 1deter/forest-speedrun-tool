# sitting 31, shared: the feathers among the roots, a hit on a bird moved before the eye, crops
def feathers():
    o=[]
    for l in g.run("find Feather_High",errors_ok=True)[0].lines:
        h=re.match(r"\s*(#-?\d+)\s+(.*)",l); a=S.PLACE.search(l)
        if h: o.append((int(h.group(1)[1:]),h.group(2)[:22],tuple(round(float(v),1) for v in a.groups()) if a else None))
    return o
def crop(names,out,box=(.2,.1,.8,.95),w=640):
    a=[Image.open(r.folder/(n+".png")).convert("RGB") for n in names]; a=[i.crop((int(i.width*box[0]),int(i.height*box[1]),int(i.width*box[2]),int(i.height*box[3]))) for i in a]; h=int(a[0].height*w/a[0].width)
    o=Image.new("RGB",(w*min(2,len(a)),h*((len(a)+1)//2))); [o.paste(i.resize((w,h),Image.LANCZOS),(k%2*w,k//2*h)) for k,i in enumerate(a)]; o.save("C:/ForestCopies/s31-%s.jpg"%out,quality=85); show("C:/ForestCopies/s31-%s.jpg"%out)
