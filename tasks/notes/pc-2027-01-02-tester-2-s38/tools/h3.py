# the rest of h2, its replay still open: 26 looks, the pictures, back
show("looks in the run",out["through"]["boat-repair"]["many"]); b.never_missing(r,out,"boat-repair","the floating cabin repaired")
S.beside(r,out,NN,"whole, crooked, whole",crop=None); S.over(r,mk); show(errs(mk)[:4])
im=Image.new("RGB",(1440,540))
for i,n in enumerate(NN):
    for j,t in enumerate(("run","replay")): im.paste(Image.open(r.folder/("%s-%s.png"%(t,n))).convert("RGB").resize((480,270)),(i*480,j*270))
im.save("C:/ForestCopies/s38-h2.jpg",quality=85)
