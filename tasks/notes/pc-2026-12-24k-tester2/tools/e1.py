"""run E: own fire and food in the start state; a burn, a hit, the bush while a body burns"""
import sys; MODE_=sys.argv[1]; sys.argv=["x"]
from c1 import *
import fa,math
from br import put,Rec,layout
f=Path("C:/ForestCopies/t63/e"); f.mkdir(exist_ok=True); ID="e2e-seamE"; L=Tail(); LS="static:TheForest.Utils.LocalPlayer Stats."; CK=B_+"Clock"; J5=f/"plots.json"
def dll6(): dll(); dll5()
def cheats2(): R_("set static:Cheats GodMode true","set static:Cheats Creative true","set static:Cheats InfiniteEnergy true","set static:Cheats NoEnemies true","tab close")
def food(o,k=0): return R_("call %s Fire2.set_Fuel 100"%near("Fire2",o[0],o[1],4)[0][0],Z+"Steak %.1f %.1f %d 1"%(o[0],o[1],k))
if MODE_=="own":
    e2e.to_title(t); e2e.load_slot(t,5); dll6(); cheats2(); R_("call %sAllOff"%W,"set %sRaining false"%W,"set static:TheForest.Utils.Scene Atmosphere.TimeOfDay 0"); A.only=["Fire"]; S.f=f; S.T=T=ab.Test(t,f,A); T.spread(); layout(T,{"own":"Fire"}); R=Rec(S,None); print(T.plots); ox,oz,_=put(R,"own","Fire")
    h=near("Fire2",ox,oz,4)[0][0]; R_(probe("Stand",ox,oz-4.5,0),"wait .7","call %s Fire2.Action_LightFire"%h,"wait 1"); print([said(b)[:80] for b in food((ox,oz),4)])
    R_("tp 650 95.1 -693 0","wait 1","shot e_own"); st("own",True); src="e2e-seamE-src"; R_("capture "+src,"waitidle 30","wait 1",timeout=60); (ST/"segments").mkdir(exist_ok=True); shutil.copyfile(ST/(src+".fosave"),ST/"segments"/(ID+".fosave")); J5.write_text(json.dumps([ox,oz])); shots(f,["e_own"]); logs_(L)
if MODE_=="rec":
    dll6(); cheats2(); R_("set static:Cheats NoEnemies false"); fa.PX,fa.PY,fa.PZ=650,95.1,-693; at=[]; sh=[]
    m=fa.begin(ID,0); q=fa.q; ck=lambda:float(b5("Clock").split()[1])
    def snap(n): at.append((n,ck())); R_("shot er_"+n); sh.append("er_"+n)
    R_(F+"Rec %s/run.txt 0.1"%f.as_posix())
    fa.spawn("a","amount_male",648,-682,100000); fa.face("a"); print(q("Douse a"),q("Burn a")[-12:]); time.sleep(1.5); fa.face("a"); snap("burn"); q("Hp a 1"); q("Kill a"); time.sleep(3.5); snap("dead")
    R_("set static:Cheats GodMode false","set "+LS+"Health 100",*["call "+LS+"hitFromEnemy 12"]*4,"wait .15"); snap("hit"); R_("set "+LS+"Health 100","set static:Cheats GodMode true"); time.sleep(4.5); snap("clean")
    B2=(667.7,-691.5); p=G.pos(); y=math.degrees(math.atan2(B2[0]-p[0],B2[1]-p[2])); d=math.hypot(B2[0]-p[0],B2[1]-p[2])
    fa.spawn("b","amount_male",668,-682,100000); print(q("Douse b"),q("Burn b")[-12:]); R_("tp %.2f %.2f %.2f %.1f"%(p[0],p[1],p[2],y),"wait .3","axis Vertical 1 %.2f"%((d-.1)/6.25),"wait %.2f"%(d/6.25+.2)); print("stands",G.pos()); snap("bush0"); q("Hp b 1"); q("Kill b"); time.sleep(1.5)
    pp=G.pos(); w=q("Where b"); print(w); x,yy,z=[float(v) for v in w.split("at ")[1].split()[:3]]; R_("tp %.2f %.2f %.2f %.1f"%(pp[0],pp[1],pp[2],math.degrees(math.atan2(x-pp[0],z-pp[2]))),"wait .5"); snap("bush"); time.sleep(4); snap("bush2"); R_(F+"Stop"); time.sleep(3); snap("bush3")
    fa.finish(m); shots(f,sh); (f/"at.json").write_text(json.dumps(at)); print(at); logs_(L); fa.logs2(L)
    from PIL import Image,ImageDraw
    o=Image.new("RGB",(4*480,2*270))
    for i,k in enumerate(sh): w=Image.open(f/(k+".png")).convert("RGB").resize((480,270)); ImageDraw.Draw(w).text((5,250),k,fill="cyan"); o.paste(w,(i%4*480,i//4*270))
    o.save("C:/ForestCopies/t63/er.jpg",quality=80)
