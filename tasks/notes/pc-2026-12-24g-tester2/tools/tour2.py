"""tour2.py <prefix> : the rest: other entries picked in each list and back, SHOW TOOL RUN, the own row while scrolling"""
import n; from n import *
pre=sys.argv[1]; N=[]; JUST="just" in sys.argv
def s(name): go("wait .35","shot %s_%s"%(pre,name),q=True); N.append("%s_%s"%(pre,name))
def wheel(d,c,x=480,y=636): real("hover",0,x,y); real("wheel",0,c,d,.05); time.sleep(.5)
own="own" in sys.argv
if own:
    G.run("set %s OverlayPlugin._host._modules[upload]._attemptsOn.Value true"%P,"set %s OverlayPlugin._host._modules[upload]._enabled.Value true"%P,errors_ok=True)
G.run("tab close","wait .3","tab runs","wait .5",errors_ok=True); k("esc"); click(300,247); time.sleep(1.2)
if not own:
    click(480,515); click(1368,853); s("tool"); click(1368,853); s("toolback")
    click(285,312); click(150,370); time.sleep(.9); s("d_hard" ); click(285,312); s("d_open"); click(150,350); time.sleep(.9); s("d_back")
    click(768,312); click(200+360,350) if 0 else click(480,389); s("sp2"); click(480,312); s("sp_open"); k("esc")
    click(1186,312); click(945,389); s("cmp2"); click(1186,312); click(945,350); s("cmp_back")
else:
    s("own0"); wheel(-120,6); s("own6"); wheel(-120,14); s("own20"); wheel(-120,20); s("own_end"); wheel(120,60); click(886,392); time.sleep(1); s("own_list"); click(710,392)
shots(D,N); w=800; h=450
o=Image.new("RGB",(w*2,h*-(-len(N)//2)))
for i,m in enumerate(N): o.paste(Image.open(D/(m+".png")).convert("RGB").resize((w,h),Image.LANCZOS),((i%2)*w,(i//2)*h))
o.save(D/(pre+"_x%d.jpg"%own),quality=82)
