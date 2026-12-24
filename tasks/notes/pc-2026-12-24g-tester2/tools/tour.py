"""tour.py <prefix> : the Runs tab at the title, real mouse, a picture a step; same in both versions"""
import n; from n import *
pre=sys.argv[1]; N=[]
def s(name): go("wait .35","shot %s_%s"%(pre,name),q=True); N.append("%s_%s"%(pre,name))
def wheel(d,c,x=480,y=636): real("hover",0,x,y); real("wheel",0,c,d,.05); time.sleep(.5)
G.run("set %s OverlayPlugin._host._modules[upload]._attemptsOn.Value true"%P,"tab close","wait .3","tab runs","wait .5",errors_ok=True)
k("esc"); s("list"); click(300,247); time.sleep(1.2); s("page")
click(376,240); s("rules"); k("esc"); s("rules_esc")
click(285,312); s("diff"); k("esc"); click(768,312); s("plane"); k("esc"); click(1186,312); s("cmp"); k("esc"); s("closed")
wheel(-120,12); s("scroll1"); wheel(-120,30); s("scroll2"); wheel(120,60); s("scroll0")
click(796,392); time.sleep(.8); s("recent"); click(886,392); time.sleep(.8); s("own"); click(710,392); time.sleep(.8)
for i,y in enumerate((555,596,474)): click(480,y); s("pick%d"%i)
click(480,596); click(1034,853); s("comparing"); click(1156,853); s("watch"); click(1034,853); s("cmpoff")
click(480,515); s("src"); json.dump(N,open("tour_%s.json"%pre,"w")) if "json" in globals() else None
D.mkdir(exist_ok=True); shots(D,N)
w=800; h=450
for part,a in enumerate((N[:10],N[10:])):
    o=Image.new("RGB",(w*2,h*-(-len(a)//2)))
    for i,m in enumerate(a): o.paste(Image.open(D/(m+".png")).convert("RGB").resize((w,h),Image.LANCZOS),((i%2)*w,(i//2)*h))
    o.save(D/("%s_%d.jpg"%(pre,part)),quality=82)
print(N); errs()
