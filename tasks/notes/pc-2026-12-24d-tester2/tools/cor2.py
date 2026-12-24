from tint import *; import lib
sys.path.insert(0,str(lib.R)+"/scripts"); import sendinput as si
W="BepInEx_Manager OverlayPlugin._host._hud"; O=Path("C:/ForestCopies/t55"); from PIL import Image; tiles=[]
def st(k):
    r=G.run("wait .5","get %s.Settings.X"%W,"get %s.Settings.Y"%W,"get %s.Settings.CornerNow"%W,"get %s.Widgets.ColumnRect"%W,"shot "+k,"wait .2",errors_ok=True); print("   %-12s"%k,[(b.lines or [b.error])[0].split(" = ")[-1][:50] for b in r[1:5]],flush=True); shots(O,[k]); im=Image.open(O/(k+".png")).convert("RGB"); w,h=im.size
    tiles.append((im.crop((0,0,w,int(h*.62))).resize((640,int(640*h*.62/w)),Image.LANCZOS)))
def click(x,y): si.point_at(x,y); time.sleep(.12); si.mouse(0,0,0,2); time.sleep(.05); si.mouse(0,0,0,4); time.sleep(.3); si.point_at(int(900*s),int(850*s))
for w,h in((1366,768),(1920,1080),(2560,1440)):
    s=h/1080.; tag=str(h); print(w,h)
    G.run("call static:UnityEngine.Screen SetResolution %d %d false"%(w,h),"wait 2","call %s.Settings.SetPosition 10 10"%W,"tab settings","set %s.Widgets.Editing true"%W,"wait .3","set %s.Widgets._page Values"%W,"wait .5",errors_ok=True)
    assert si.bring_to_front(),"front"
    st(tag+"def"); click(int(370*s),int(506*s)); st(tag+"R"); click(int(280*s),int(506*s)); st(tag+"L")
    # the grip is the yellow bar at the column's right end
    r=[float(v) for v in re.findall(r"-?[\d.]+",G.get(W.split()[0],"OverlayPlugin._host._hud.Widgets.ColumnRect"))]; print("   rect",r)
    im=Image.open(O/(tag+"L.png")).convert("RGB"); W_,H_=im.size; px=[(x,y) for x in range(0,W_//2) for y in range(int(24*s)-1,int(24*s)+2) if (lambda c:c[0]>200 and 160<c[1]<230 and c[2]<60)(im.getpixel((x,y)))]; gx=max(p_[0] for p_ in px)-int(3*s); print("   grip x",gx)
    si.point_at(gx,int(24*s)); time.sleep(.2); si.mouse(0,0,0,2); time.sleep(.1)
    for k in range(1,11): si.point_at(int(gx+(W_*.62-gx)*k/10),int(24*s+(H_*.55-24*s)*k/10)); time.sleep(.04)
    time.sleep(.2); si.mouse(0,0,0,4); st(tag+"D")
G.run("call %s.Settings.SetPosition 10 10"%W,"set %s.Widgets.Editing false"%W,"tab close","call static:UnityEngine.Screen SetResolution 1920 1080 false","wait 1")
h=max(q.size[1] for q in tiles); o=Image.new("RGB",(2560,h*3)); [o.paste(q,(i%4*640,i//4*h)) for i,q in enumerate(tiles)]; o.save(O/"cor2.jpg",quality=85)
