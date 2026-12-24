import film as f,rk,sys,re,os
n=sys.argv[1]; p=os.path.getsize(rk.q.LOG); rk.click(230,680); F=f.film(float(sys.argv[2]) if len(sys.argv)>2 else 19)
f.sheet(F,n); rk.shot(n+"_end"); print(len(F),"stills",f.still(F))
print("\n".join(l[:330] for l in rk.log(p,"(?i)load|0.5 s wait|xception|control")[-25:]))
