from PIL import Image
nm=[]
for k,(W_,H_,F_) in {"1080":(1920,1080,False),"1440":(2560,1440,False),"1664":(2560,1664,True)}.items():
    r.window(W_,H_,F_); g.run("wait 1"); w.open_runs(r); w.page(r,"zz-any"); g.run("wait 0.6"); f=m.take(r,"r2-"+k,1)
    hit=[t[0] for t in f.texts() if re.search("speedrun|website|open|deter",t[0].text.lower())]; show(k,[(t.text,[round(v) for v in t.ink]) for t in hit][:6]); nm.append((k,hit))
    im=Image.open(r.folder/("r2-"+k+".png")).convert("RGB"); show(im.size)
g.run("tab close",errors_ok=True)
