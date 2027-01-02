# the smear in c-re1, large; what was there
i=Image.open(r.folder/"c-re1.png").convert("RGB"); j=Image.open(r.folder/"c-empty.png").convert("RGB"); W0,H0=i.size; B=(int(W0*.38),int(H0*.27),int(W0*.47),int(H0*.37)); o=Image.new("RGB",(1400,500)); [o.paste(k.crop(B).resize((700,int(700*(B[3]-B[1])/(B[2]-B[0])))),(n*700,0)) for n,k in enumerate((i,j))]; o.save("C:/ForestCopies/s30-c3.jpg",quality=88)
show([l.strip()[:150] for l in g.run("find Feather",errors_ok=True)[0].lines][:12])
