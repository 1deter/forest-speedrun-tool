exec(open("C:/ForestCopies/t99/rr.py").read())
H=r.shared("edit_hud"); Q=r.shared("practice_page"); tag=sys.argv[1]
def prof(tag,words):
    H.to(r,"list"); W=H.path(r,H.HUD); run("set %s._profileOpen true"%W,"wait .6"); print(tag,"profiles",H.hud(r,"_names.Count"),"open",H.hud(r,"_profileOpen")); f=Q.frame(r,"pf"+tag)
    b=[(a[0].text,[round(v) for v in a[0].ink],round(a[0].alpha,2)) for a in f.texts() if a[0].text in("NEW","DUPLICATE","RENAME","DELETE","RESET")]; print(b)
    for w,k,al in b:
        if w not in words: continue
        r.real("hover",.2,int(k[0]+k[2]/2),int(k[1]+k[3]/2)); time.sleep(.8); f2=Q.frame(r,"pfh"+tag); old={a[0].text for a in f.texts()}
        print(w,al,[(a[0].text,[round(v) for v in a[0].ink]) for a in f2.texts() if a[0].text not in old]); im=Image.open(FO/(r.shot("pf"+tag+w)+".png")).convert("RGB"); x,y=k[0],k[1]; z=im.height/1080
        im.crop((max(0,int(x-450*z)),max(0,int(y-230*z)),min(im.width,int(x+450*z)),min(im.height,int(y+200*z)))).resize((900,430)).save("C:/ForestCopies/t99/out/p%s-%s.jpg"%(tag,w),quality=88)
    return W,b
try:
    for W0,H0 in((2560,1664),(1920,1080)):
        run("call static:UnityEngine.Screen SetResolution %d %d false"%(W0,H0),"wait 2"); W,b=prof("%s%d"%(tag,H0),("DELETE",)); run("set %s._profileOpen false"%W); H.close(r)
finally: run("tab close")
