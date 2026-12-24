"""sea.py rec|esc|restart|menus : item 6. A fire lit before the run is in the start state; broken in the run; the watcher stands 300 m west of it"""
from br import *; from r2b import *; from b27 import fl; from look import play
import shutil,subprocess,lib
Z="call static:Zq1 "; C=M+"._clock"; mode=sys.argv[1]; J=Path("lastsea.json"); TG="call static:TheForest.Utils.LocalPlayer Inventory.TogglePauseMenu"
OPT='call "HudGui/PauseMenu/Panel - Main/Button - Options" GameObject.SendMessage OnClick'; DG='call "HudGui/PauseMenu/LeftScreenAnchor/Panel - Options/Option Panel_Graphics(Clone)/Window/DynamicAspectRatioContainer/Display/Button - GamePlay" GameObject.SendMessage OnClick'
CH=["set static:Cheats %s true"%c for c in ("GodMode","InfiniteEnergy","NoEnemies","Creative")]
def dll(): R_("call static:System.Reflection.Assembly LoadFrom C:/ForestCopies/t53/probe/out/Zq1.dll","set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear")
at_=lambda l,p,r=1.6:[q for q in l if q.root!="" and ((q.p[0]-p[0])**2+(q.p[2]-p[2])**2)**.5<r]
def fsum(l,p): a=at_(l,p); return (sum(q.sort=="mesh" and "Nature" not in q.root for q in a),)+fl(a)
def steps(s,p,t0):
    o=[];last=None
    for c,l in s:
        v=fsum(l,p)
        if v!=last: o.append("%+.2f %s"%(c-t0,v)); last=v
    return " | ".join(o)
if mode=="rec":
    f=folder("sea"); A.only=["Fire","Shelter"]
    class S: pass
    S.f=f; S.T=T=ab.Test(t,f,A); S.M=M; ID="e2e-sea-"+f.name[-6:]
    if G.get(P,M+"._camOn")=="True": R_(tg,"wait 2")
    R_(*CH,"tab close","call %s %s._timer.SelectComparison Best"%(P,M)); dll(); T.spread(); layout(T,{"load":"Fire","hut":"Shelter"}); R=Rec(S,None); at=[]
    x,z,w=put(R,"load","Fire"); put(R,"hut","Shelter"); R_(probe("Stand",x,z-4.5,0),"wait .7"); h,p=near("Fire2",x,z,4)[0]; R_("call %s Fire2.Action_LightFire"%h,"wait 5.5",probe("Drawn",x,z,8,f/"before.run.txt"),"shot run_before"); print("fire",p,fsum(ab.things((f/"before.run.txt").read_text(encoding="utf-8")),p))
    src="e2e-seasrc-"+f.name[-6:]; R_("capture "+src,"waitidle 30","wait 1",timeout=60); (ST/"segments").mkdir(exist_ok=True); shutil.copyfile(ST/(src+".fosave"),ST/"segments"/(ID+".fosave")); a,b,c=G.pos()
    e2e.segments(t,"[segment]\nid       = %s\nname     = e2e sea\ncategory = e2e\nspawn    = %.2f %.2f %.2f 0.00 0.00\nstart    = zone %.2f %.2f %.2f 3.00\nend      = zone %.2f %.2f %.2f 3.00\nsplit    = Finish"%(ID,a,b,c,a,b+40,c,a,b+90,c))
    def look(n,*pre):
        r=R.do(*pre,T.clock(),"shot run_"+n); at.append([n,[float(e2e.parse_value(q.lines[0]).split()[0]) for q in r if "Elapsed" in q.cmd][-1]])
    m=t.log.mark(); R_("tab close","select "+ID,"restart "+ID,timeout=90); R_("wait 2","tp %.2f %.2f %.2f 0"%(a,b+40,c),"wait .5"); print(G.get(P,M+"._timer.Status"))
    look("lit",probe("Stand",x,z-4.5,0),"wait 1.5"); hb=sorted(near("BuildingHealth",x,z,4),key=lambda q:e2e.dist(q[1],p))[0]
    L=["call %s BuildingHealth.Collapse %.2f,%.2f,%.2f"%((hb[0],)+tuple(hb[1]))]
    for k in range(26): L+=["wait %s"%(.05 if k<22 else .8),T.clock(),probe("Drawn",x,z,8,f/("brk_%d.run.txt"%k))]
    r=R.do(*L); tm=[float(e2e.parse_value(q.lines[0]).split()[0]) for q in r if q.cmd.startswith("get ")]
    s=[(v,ab.things((f/("brk_%d.run.txt"%k)).read_text(encoding="utf-8"))) for k,v in enumerate(tm)]; print("run",steps(s,p,tm[0]-.05)); look("gone")
    look("p1","press Esc","wait 1"); look("opt",OPT,"wait .8",DG,"wait .8"); R_("press Esc","wait .8","press Esc","wait .8"); look("out","wait .5")
    R_("tp %.2f %.2f %.2f 0"%(a,b+90,c),"wait .5"); print("finished",t.log.wait(r"finished in (\S+)",m,20,"finish").group(1)); shots(f,["run_before"]+["run_"+q[0] for q in at])
    J.write_text(json.dumps(dict(f=str(f),id=ID,src=src,x=x,z=z,p=list(p),t0=tm[0]-.05,at=dict(at),far=[352,z]))); print(J.read_text()); sys.exit()
j=json.loads(J.read_text()); f=Path(j["f"]); ID=j["id"]; at=j["at"]; x,z,p,t0=j["x"],j["z"],j["p"],j["t0"]; FAR=j["far"]
class S: pass
S.M=M; S.f=f
class T_: pass
S.T=T_; T_.folder=f; R=Rec(S,None); R.c=C; n=[]
def go(k,*pre): n.append(k); return list(pre)+["shot "+k,"wait .15"]
def esc(): r=subprocess.run([sys.executable,str(lib.R)+"/scripts/sendinput.py","key","0","01","0.06"],capture_output=True,text=True); print("real Esc",(r.stdout+r.stderr).strip()[-120:])
def watch():
    R_(Z+"Watch")
    for _ in range(60):
        if G.get(P,M+"._camOn")=="True": break
        time.sleep(.25)
    else: print("WATCH is not on")
    R_("wait 1.5","set %s %s._camView FirstPerson"%(P,M))
def to(T,pause="true"): return ["set %s %s.Paused true"%(P,C),"set %s %s._camSnap true"%(P,M),"set %s %s.T %.3f"%(P,C,T),"set %s %s.Paused %s"%(P,C,pause),"wait .8"]
def zd(a,b):
    A_,B_=[{l.split("|")[0]:l.split("|")[1:] for l in (f/(k+".txt")).read_text().splitlines()} for k in(a,b)]; d=[k for k in B_ if A_.get(k,[0]*4)[1:3]!=B_[k][1:3]]; e=[k for k in B_ if A_.get(k,[0]*4)[3]!=B_[k][3]]; print("zones %s -> %s: %d of %d differ, showing or not %d"%(a,b,len(d),len(B_),len(e)),[(A_[k][0],A_[k][2][:20],B_[k][2][:20]) for k in d[:3]])
def fire(tag):
    q=ab.things((f/(tag+".txt")).read_text(encoding="utf-8")); print("fire",tag,fsum(q,p),"of all",len(q)); return q
def sheet(out,w=640,h=360,c=3):
    from PIL import Image,ImageDraw
    o=Image.new("RGB",(c*w,-(-len(n)//c)*h))
    for i,k in enumerate(n): im=Image.open(f/(k+".png")).convert("RGB").resize((w,h),Image.LANCZOS); ImageDraw.Draw(im).text((5,h-14),k,fill="yellow"); o.paste(im,(i%c*w,i//c*h))
    o.save("C:/ForestCopies/t55/"+out,quality=85)
L_=Tail()
def done(out): shots(f,n); sheet(out); print("log",[l.split("]",1)[-1].strip()[:260] for l in L_() if "Bridge #" not in l and re.search(r"Exception|not all kept|not put back|swatch|failed|\[Error|not shown",l)])
if mode=="esc":
    if "nofresh" not in sys.argv: e2e.to_title(t); e2e.load_slot(t,5)
    R_(*CH,"tab close","select "+ID); dll(); R_("restore "+j["src"],"waitidle 40","wait 2",probe("Stand",x,z-4.5,0),"wait 2",probe("Drawn",x,z,8,f/"e_own.txt"),*go("e_own"),timeout=90)
    R_(probe("Stand",FAR[0],FAR[1],90),"wait 3",Z+"Snap %s/e_z0.txt"%f.as_posix(),*go("e_far")); p0=G.pos(); watch()
    R_(*to(at["lit"]),*go("e_lit"),probe("Drawn",x,z,8,f/"e_lit.txt")); fire("before.run"); fire("e_own"); fire("e_lit")
    q=play(R,t0-.5,x,z,8,45,.0,"e",False); print("replay",steps(q,p,t0)); R_(*to(at["gone"]),*go("e_gone"))
    R_(*go("e_menu",TG,"wait .9"),*go("e_opt",OPT,"wait .9",DG,"wait .8"),"press Esc","wait .8",*go("e_closed","press Esc","wait .9")); print("on",G.get(P,M+"._camOn"))
    esc(); R_("wait 3",Z+"Snap %s/e_z1.txt"%f.as_posix(),*go("e_after")); print("camera",G.get(P,M+"._camOn"),"moved %.2f m"%e2e.dist(p0,G.pos())); zd("e_z0","e_z1")
    R_(probe("Stand",x,z-4.5,0),"wait 3",probe("Drawn",x,z,8,f/"e_back.txt"),*go("e_back")); a_,b_=fire("e_own"),fire("e_back"); print("own before / after:",ab.line_of(ab.differences(a_,b_))[:300] or "same"); done("sea_esc.jpg")
if mode=="restart":
    R_("tab close","select "+ID,"restart "+ID,"wait 4",Z+"Snap %s/r_z0.txt"%f.as_posix(),probe("Drawn",x,z,8,f/"r_ref.txt"),*go("r_ref"),timeout=90); p0=G.pos()
    R_(probe("Stand",FAR[0],FAR[1],90),"wait 3"); watch(); R_(*to(t0+.6,"false"),*go("r_rep"),"set %s %s._camView ThirdPerson"%(P,M),"restart "+ID,"wait 4",Z+"Snap %s/r_z1.txt"%f.as_posix(),probe("Drawn",x,z,8,f/"r_after.txt"),*go("r_after"),timeout=90)
    print("camera",G.get(P,M+"._camOn"),"moved %.2f m"%e2e.dist(p0,G.pos())); zd("r_z0","r_z1"); a_,b_=fire("r_ref"),fire("r_after"); print("start alone / after replay:",ab.line_of(ab.differences(a_,b_))[:300] or "same"); done("sea_restart.jpg")
if mode=="menus":
    R_(probe("Stand",FAR[0],FAR[1],90),"wait 3"); watch()
    R_(*to(at["p1"]),*go("m_theirs"),*go("m_both",TG,"wait .9"),*go("m_both_opt",OPT,"wait .9",DG,"wait .8"),"press Esc","wait .8",*go("m_closed","press Esc","wait .9"),*to(at["opt"]),*go("m_theirs_opt"),*go("m_both2",TG,"wait .9"),*go("m_closed2","press Esc","wait .9"),*to(at["out"]),*go("m_out")); print("on",G.get(P,M+"._camOn"))
    R_(tg,"wait 2",*go("m_end")); done("sea_menus.jpg")
if mode=="rows":
    R_(probe("Stand",FAR[0],FAR[1],90),"wait 3",*go("b_before")); watch()
    st=["axis Vertical -1 0.2","wait .35"]
    R_(*to(at["gone"]),TG,"wait .9",OPT,"wait .9",*go("o_0"),*go("o_1",*st),*go("o_2",*st),*go("o_3",*st),*go("o_4",*st),"press Esc","wait .8","press Esc","wait .9",timeout=60)
    print("on",G.get(P,M+"._camOn")); R_(tg,"wait 3",*go("b_after"),"wait 4",*go("b_after7"),"axis Vertical 1 0.3","wait .4","axis Vertical -1 0.3","wait 1",*go("b_walked"),probe("Stand",x,z,90),"wait 2",probe("Stand",FAR[0],FAR[1],90),"wait 3",*go("b_again")); done("sea_rows.jpg")
