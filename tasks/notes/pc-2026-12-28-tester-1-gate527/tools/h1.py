exec(open("C:/ForestCopies/t99/rr.py").read())
Q=r.shared("practice_page"); SID="e2e-t99-untimed"
e2e.segments(r.context(),"[segment]\nid       = %s\nname     = %s\ncategory = e2e\nspawn    = 428.00 78.48 -4.00 90.00 0.00\n"%(SID,SID))
R0=run("setting features.Timing")[0].lines; print("Timing now",R0)
def at(W,H,timing):
    n="%d-%s"%(H,timing); run("setting features.Timing "+timing,"wait 0.4")
    Q.show(r,SID,Q.EDIT); f=Q.frame(r,"t"+n+"-b"); t=[x[0] for x in f.texts() if Q.pages_words(x[0].text)=="TIMES"]
    if not t: print(n,"no TIMES;",Q.texts(f)[:40]); return
    x,y,w,h=t[0].ink; r.real("hover",0.3,int(x+w/2),int(y+h/2)); time.sleep(.6); f2=Q.frame(r,"t"+n+"-h")
    print(n,"Screen",g.get("static:UnityEngine.Screen","width"),g.get("static:UnityEngine.Screen","height"),"beside",g.get("static:ForestOverlay.Core.UiKit","_tipBeside"),"TIMES at",[round(v) for v in t[0].ink])
    old={(a[0].text,tuple(round(v) for v in a[0].ink)) for a in f.texts()}
    new=[(a[0].text,[round(v) for v in a[0].ink]) for a in f2.texts() if (a[0].text,tuple(round(v) for v in a[0].ink)) not in old]
    print("   new texts with the mouse on it:",new[:8]); print("   EDIT, NAME, TIMED:",[(a[0].text,[round(v) for v in a[0].ink]) for a in f2.texts() if Q.pages_words(a[0].text) in("EDIT","NAME","TIMED",SID.upper())])
    im=Image.open(FO/(r.shot("s"+n)+".png")).convert("RGB"); k=H/1080; s=(max(0,int(x-60*k)),max(0,int(y-130*k)),min(im.width,int(x+1100*k)),int(y+220*k)); im.crop(s).resize((1000,int(1000*(s[3]-s[1])/(s[2]-s[0])))).save("C:/ForestCopies/t99/out/h%s.jpg"%n,quality=88)
try:
    for W,H in((2560,1664),(1920,1080),(1024,768)):
        run("call static:UnityEngine.Screen SetResolution %d %d false"%(W,H),"wait 2")
        for o in("on","off"): at(W,H,o)
finally:
    run("setting features.Timing restore","call static:UnityEngine.Screen SetResolution 1920 1080 false","tab close","wait 1"); print("Timing after",run("setting features.Timing")[0].lines)
ims=[Image.open("C:/ForestCopies/t99/out/h%s.jpg"%n) for n in("1664-on","1664-off","1080-on","1080-off","768-on","768-off") if __import__("os").path.exists("C:/ForestCopies/t99/out/h%s.jpg"%n)]
s=Image.new("RGB",(1000,sum(i.height+8 for i in ims)),"red"); y=0
for i in ims: s.paste(i,(0,y)); y+=i.height+8
s.save("C:/ForestCopies/t99/out/hints.jpg",quality=88)
