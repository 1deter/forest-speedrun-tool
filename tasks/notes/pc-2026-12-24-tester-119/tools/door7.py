import film as f,rk,sys,os
n=sys.argv[1]; p=os.path.getsize(rk.q.LOG); rk.key("12",.15); F=f.film(24)
f.sheet(F,n); rk.shot(n+"_end"); print(len(F),"stills",f.still(F))
print("\n".join(l[:330] for l in rk.log(p,"(?i)endgame|vault|xception|freeze|hitch")[-15:]))
