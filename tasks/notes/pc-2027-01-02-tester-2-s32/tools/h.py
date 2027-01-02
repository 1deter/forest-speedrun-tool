# sitting 32, shared: a small picture, the ghost in the hands, what a handle's components say
def sm(n,box=None,w=800):
    i=Image.open(r.folder/(n+".png")).convert("RGB"); i=i.crop(tuple(int(v*(i.width,i.height)[k%2]) for k,v in enumerate(box))) if box else i
    i=i.resize((w,int(i.height*w/i.width)),Image.LANCZOS); i.save("C:/ForestCopies/s32-%s.jpg"%n,quality=82); show("C:/ForestCopies/s32-%s.jpg"%n)
def ln(*a,t=60): return [(q.error or " ".join(q.lines)).split("returned ")[-1][-230:] for q in g.run(*a,errors_ok=True,timeout=t)]
GH="get %s Create._currentGhost"%LP
