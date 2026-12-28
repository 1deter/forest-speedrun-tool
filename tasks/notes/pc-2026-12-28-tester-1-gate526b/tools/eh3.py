exec(open("C:/ForestCopies/t97/rr.py").read())
H=r.shared("edit_hud"); Q=r.shared("practice_page")
try:
    H.to(r,"list"); W=H.path(r,H.HUD); run("set %s._profileOpen true"%W,"wait .6"); print("profiles",H.hud(r,"_names.Count"),"open",H.hud(r,"_profileOpen")); f=Q.frame(r,"pf")
    b=[(a[0].text,a[0].ink,round(a[0].alpha,2)) for a in f.texts() if a[0].text in("DELETE","RESET")]; print(b)
    for w,k,al in b:
        r.real("hover",.2,int(k[0]+k[2]/2),int(k[1]+k[3]/2)); time.sleep(.7); f2=Q.frame(r,"pfh"); old={a[0].text for a in f.texts()}
        print(w,al,[(a[0].text,[round(v) for v in a[0].ink]) for a in f2.texts() if a[0].text not in old]); im=Image.open(FO/(r.shot("pf"+w)+".png")).convert("RGB"); x,y=int(k[0]),int(k[1]); im.crop((max(0,x-400),max(0,y-150),max(0,x-400)+800,max(0,y-150)+300)).save("C:/ForestCopies/t97/out/hud-%s.jpg"%w)
finally: run("set %s._profileOpen false"%W); H.close(r); run("tab close")
