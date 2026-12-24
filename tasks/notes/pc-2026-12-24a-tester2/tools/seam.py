"""seam.py: item 5's run: start state with 4 sticky bombs; hut, bomb, Esc + OPTIONS, 300 m west"""
from br import *; from r2b import *
ID="e2e-seam"; Z="call static:Zq1 "; f=folder("seam"); A.only=["Shelter"]
class S: pass
S.f=f; S.T=T=ab.Test(t,f,A); S.M=M
OPT='call "HudGui/PauseMenu/Panel - Main/Button - Options" GameObject.SendMessage OnClick'
if G.get(P,M+"._camOn")=="True": G.run(tg,"wait 2")
G.run(*["set static:Cheats %s true"%c for c in ("GodMode","InfiniteEnergy","NoEnemies","Creative")],"tab close","call %s %s._timer.SelectComparison Best"%(P,M))
R_("call static:System.Reflection.Assembly LoadFrom C:/ForestCopies/t53/probe/out/Zq1.dll","set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear")
amount(29,4); R_(*[put_(29,k,"StickyProjectile") for k in range(4)]); T.spread(); layout(T,{"hut":"Shelter"}); print("hut at",T.plots)
R_(probe("Stand",650,-693,270),"wait 1.5"); R_("capture e2e-seam-src","wait 1",timeout=60); (ST/"segments").mkdir(exist_ok=True); shutil.copyfile(ST/"e2e-seam-src.fosave",ST/"segments"/(ID+".fosave")); x,y,z=G.pos()
e2e.segments(t,"[segment]\nid       = %s\nname     = e2e seam\ncategory = e2e\nspawn    = %.2f %.2f %.2f 270.00 0.00\nstart    = zone %.2f %.2f %.2f 3.00\nend      = zone %.2f %.2f %.2f 3.00\nsplit    = Finish"%(ID,x,y,z,x,y+40,z,x-300,y+90,z))
R=Rec(S,None); at=[]
def look(n,*pre):
    r=R.do(*pre,T.clock(),"shot run_"+n); at.append([n,[float(e2e.parse_value(b.lines[0]).split()[0]) for b in r if "Elapsed" in b.cmd][-1]])
m=t.log.mark(); R_("tab close","select "+ID,"restart "+ID,timeout=90); R_("wait 2","tp %.2f %.2f %.2f 270"%(x,y+40,z),"wait .5"); print(G.get(P,M+"._timer.Status"),bonus(29,4))
hx,hz,w=put(R,"hut","Shelter"); look("hut",probe("Stand",hx,hz-7,0),"wait 1")
R_("call %s Inventory.Equip 29 false"%LP,"wait 1.2","call %s Inventory.ThrowProjectile"%LP); look("bomb","wait .4"); look("boom","wait 3.5"); print("after the throw",bonus(29,4))
look("p1","press Esc","wait .9"); look("opt",OPT,"wait 1"); R_("press Esc","wait .8","press Esc","wait .8")
R_(probe("Stand",650,-693,270),"wait .5",Z+"Go 352 -693 25","wait 5"); look("way"); look("far","wait 9")
R_("tp %.2f %.2f %.2f 270"%(x-300,y+90,z),"wait .5"); print("finished",t.log.wait(r"finished in (\S+)",m,20,"finish").group(1)); shots(f,["run_"+a[0] for a in at])
R_(probe("Stand",650,-693,270),"wait 1"); (f/"at.json").write_text(json.dumps(at)); open("lastseam.txt","w").write(str(f)); print(f,at)
