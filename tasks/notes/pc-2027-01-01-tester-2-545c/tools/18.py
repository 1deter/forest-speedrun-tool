import subprocess,sys
S_=r.shared("side_by_side"); g.run("wait 2",S_.equip(80),"wait 4"); show("hand",g.get(LP,"Inventory.RightHand._itemId"),"line",OPEN())
g.run(LN,"wait 1.5"); show("line",OPEN()); pic("18-before")
p=subprocess.Popen([sys.executable,str(e2e.ROOT/"scripts"/"sendinput.py"),"click","0.3","60","60","left","1.5"],cwd=str(e2e.ROOT))
for i in range(4): r.shot("18-c%d"%i)
p.wait(); show("line",OPEN()); g.run("wait 1.5")
# a death that is the last one
if OPEN()=="True": L.close(r)
r.set("deaths","_choiceCfg.Value","GameDeath"); b("get player PlayerStats.DeadTimes","set player PlayerStats.DeadTimes 1"); k=r.mark(); g.run(LN,"wait 0.5"); r.real("hover",0,60,60); g.run("wait 0.3"); show("before",cur(),OPEN())
n=int(g.get(DH,"Deaths")); g.run("call player PlayerStats.Hit 500 true Physical","wait 5",errors_ok=True); show("deaths",int(g.get(DH,"Deaths"))-n,"pointer",cur(),OPEN()); pic("18-dying")
r.until("the title",lambda: not e2e.in_game(g),45); g.run("wait 5"); show("title; pointer",cur(),"line",OPEN()); pic("18-title")
L.close(r); g.run("wait 1"); r.real("hover",0.2,400,300); show("line",OPEN(),"moved",cur()); pic("18-closed"); r.real("click",0.2,300,486); g.run("wait 1.5"); pic("18-click"); show([l.split("] ",1)[-1][:200] for l in r.said(k).splitlines() if ("Death (" in l or "Cursor:" in l)],errs(k))
