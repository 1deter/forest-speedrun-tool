"""film.py: start ENTER is pressed by the caller; grabs the top centre of the window for as long as asked"""
from rel import *
from h import _mine
def film(tag,secs,until=None,box=(.25,0,.75,.2),every=0.0,after=6):
    """grabs a crop until `secs` or `after` s past the log pattern; returns [(t,image)]"""
    front(); i=_mine(); W=i[4]-i[2]; H=i[5]-i[3]; b=(i[2]+int(W*box[0]),i[3]+int(H*box[1]),i[2]+int(W*box[2]),i[3]+int(H*box[3]))
    p=os.path.getsize(q.LOG) if until else 0; t0=time.time(); hit=None; O=[]; n=0
    while time.time()-t0<secs:
        n+=1; O.append((time.time()-t0,ImageGrab.grab(b,all_screens=True).convert("RGB")))
        if until and hit is None and n%8==0 and log(p,until): hit=time.time(); O=O[-150:]; print("hit at %.1f"%(hit-t0),log(p,until)[:2])
        if hit and time.time()-hit>after: break
        if not hit and until: O=O[-150:]
        if every: time.sleep(every)
    return O
def strip(O,tag,cols=3,w=640):
    """the frames whose picture differs from the one before (coarse), on a sheet"""
    from PIL import ImageChops,ImageStat,ImageDraw
    K=[]
    for t,im in O:
        s=im.resize((160,40)).convert("L")
        if not K or max(ImageStat.Stat(ImageChops.difference(s,K[-1][2])).mean)>2.0 or t-K[-1][0]>1.0: K.append((t,im,s))
    K=K[:60]; h=im.height*w//im.width; o=Image.new("RGB",(w*cols,(h+4)*((len(K)+cols-1)//cols)))
    for n,(t,im,s) in enumerate(K):
        x=im.resize((w,h)); ImageDraw.Draw(x).text((3,h-14),"%.2f"%t,fill=(0,255,0)); o.paste(x,(n%cols*w,n//cols*(h+4)))
    f=os.path.join(SH,tag+".jpg"); o.save(f,quality=85); print(len(O),"frames,",len(K),"on the sheet",f)
