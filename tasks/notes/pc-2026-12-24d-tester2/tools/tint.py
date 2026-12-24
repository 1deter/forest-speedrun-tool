"""tint.py: item 4's run: hut, bomb, Esc, OPTIONS, GAMEPLAY, other tint and opacity"""
from br import *; from r2b import amount,put_,LP,bonus
f=folder("tint"); A.only=["Shelter"]
class S_: pass
S=S_(); S.f=f; S.T=T=ab.Test(t,f,A); S.M=T.run_module
D='"HudGui/PauseMenu/LeftScreenAnchor/Panel - Options/Option Panel_Graphics(Clone)/Window/DynamicAspectRatioContainer/%s"'
click=lambda o:"call %s GameObject.SendMessage OnClick"%o
TI,OP=D%"GamePlay/Interface/Option - Ghost Tint/Popup List",D%"GamePlay/Interface/Option - Ghost Opacity/Slider"
if __name__=="__main__":
    G.run(*["set static:Cheats %s true"%c for c in ("GodMode","InfiniteEnergy","NoEnemies","Creative")],"tab close","call %s %s._timer.SelectComparison Best"%(P,S.M))
    T.spread(); layout(T,{"hut":"Shelter"}); T.spot(); R=Rec(S,None); at=[]; amount(29,3)
    def look(n,*pre):
        r=R.do(*pre,T.clock(),"shot run_"+n); at.append([n,[float(e2e.parse_value(b.lines[0]).split()[0]) for b in r if "Elapsed" in b.cmd][-1]])
    R.begin(); hx,hz,w=put(R,"hut","Shelter"); look("w",probe("Stand",hx,hz-16,0),"wait 1")
    R.do("call %s Inventory.Equip 29 false"%LP,"wait 1.2","call %s Inventory.ThrowProjectile"%LP); look("boom","wait 3.8")
    look("slide","press Esc","wait .8",click('"HudGui/PauseMenu/Panel - Main/Button - Options"'),"wait .1"); R.do("wait 1")
    look("t0",click(D%"Display/Button - GamePlay"),"wait .8")
    look("t1","set %s UIPopupList.value 2"%TI,"wait .7"); look("t2","set %s UISlider.value 0.8"%OP,"wait .7")
    look("ctl",click(D%"GamePlay/Button - Control settings"),"wait .8"); look("t3",click(D%"ControlSettings/Button - GamePlay"),"wait .8")
    look("bsl","press Esc","wait .1"); look("back","wait 1"); look("out","press Esc","wait .8")
    R.do("press Esc","wait .8",click('"HudGui/PauseMenu/Panel - Main/Button - Options"'),"wait .8","set %s UIPopupList.value 1"%TI,"set %s UISlider.value 0.3"%OP,"wait .5"); print("own now",G.get(TI,"UIPopupList.value"),G.get(OP,"UISlider.value")); R.do("press Esc","wait .8","press Esc","wait .8")
    m=t.log.mark(); R.do("tp %.2f %.2f %.2f 0"%T.end,"wait 0.5"); print("finished",t.log.wait(r"finished in (\S+)",m,20,"finish").group(1)); shots(f,["run_"+a[0] for a in at])
    (f/"at.json").write_text(json.dumps(at)); open("lastpm.txt","w").write(str(f)+"\n"+ab.SPOT); (f/"hut.json").write_text(json.dumps([hx,hz])); print(f,at)
