V=P.load_file(e2e.ROOT/"tests"/"rounds"/"18_views.py","r18h"); lp=V.lib(r); vg=lambda f: V.get(r,f); vp=lambda f: V.path(r,f); F=lp.first(r)
def words(n): show(n,[t[0].text.strip() for t in fr(n).texts() if t[0].text.strip()][:90])
def near(n,text,part=False): return find(n,text,part=part)
t0=time.time(); mk=r.mark()
def crop(out,names,box=None,cols=2,w=1500):
    a=[Image.open(r.folder/(n+".png")).convert("RGB") for n in names]; a=[i.crop(box) if box else i for i in a]; W,H=a[0].size
    s_=Image.new("RGB",(W*cols,H*((len(a)+cols-1)//cols)))
    for i,x_ in enumerate(a): s_.paste(x_,(i%cols*W,i//cols*H))
    if s_.width>w: s_=s_.resize((w,s_.height*w//s_.width))
    s_.save("C:/ForestCopies/mn/%s.png"%out)
def end(): show("errs",errs(mk),"s",round(time.time()-t0))
