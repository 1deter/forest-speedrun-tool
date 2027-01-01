mk=r.mark(); g.run("tab close","wait 0.4"); LK=e2e.PLUGIN+" "+g.mod("livelink")+"."; lv=lambda f: S.value(g.run("get %s%s"%(LK,f))[0])
url=e2e.parse_value(g.run("get %sBaseUrl"%LK)[0].lines[0]); show("local site",("localhost" in url or "127.0.0.1" in url)); SZ=[(1920,1080),(1366,768),(1280,720),(1024,768),(2560,1440)]
def crop(out,names,bx,cols,w):
    a=[]
    for n in names:
        i=Image.open(r.folder/(n+".png")).convert("RGB"); W,H=i.size; i=i.crop((int(bx[0]*W),int(bx[1]*H),int(bx[2]*W),int(bx[3]*H))); a.append(i.resize((w,int(i.height*w/i.width)),Image.LANCZOS))
    h=max(i.height for i in a); s_=Image.new("RGB",((w+6)*cols,(h+6)*((len(a)+cols-1)//cols)),"white")
    for k,i in enumerate(a): s_.paste(i,(k%cols*(w+6),k//cols*(h+6)))
    o=str(r.folder/(out+".jpg")); s_.save(o,quality=82); show(o,s_.size)
def sizes(tag,szs):
    for W,H in szs:
        g.run("call static:UnityEngine.Screen SetResolution %d %d False"%(W,H),"wait 2"); show(tag,W,H,"got",[g.get("static:UnityEngine.Screen",q) for q in ("width","height")]); r.shot("%s-%d"%(tag,W)); show("hintH",lv("_hintH"))
if "localhost" in url or "127.0.0.1" in url:
    r.undo("call "+LK+"Stop \"test\""); g.run("call %sOpenSession"%LK,"wait 3",errors_ok=True); show("phase",lv("_phase")); b("steps Walk to the cave | Say what you see ~ Done"); g.run("wait 1")
    sizes("two",SZ); crop("two-a",["two-%d"%q[0] for q in SZ[:4]],(0.28,0,0.72,0.42),2,760); crop("two-b",["two-2560"],(0.28,0,0.72,0.42),1,760)
r.window(*m.BIG); show(errs(mk))
