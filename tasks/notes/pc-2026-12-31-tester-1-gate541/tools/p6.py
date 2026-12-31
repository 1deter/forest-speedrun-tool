exec(open("C:/ForestCopies/t144/tools/A.py").read())
def st(w): show(w,exact()[0],text(),"X/Y drawn",[last(q) for q in g.run("get %s %s._sText[0]"%(e2e.PLUGIN,g.mod("optionmenus")),errors_ok=True)])
m=r.mark()
for t in ("0.1","500"):
    clk(700,487,.4); typ(t); typ("ENTER"); time.sleep(.4); st("X "+t); cap("6x"+t[0])
clk(700,697,.4); typ("400"); typ("ENTER")
for t in ("36.6","36.5"):
    clk(700,487,.4); typ(t); typ("ENTER"); time.sleep(.4); st("X "+t+" at 400"); cap("6y"+t[-1])
si("drag",.1,490,487,560,487,.6); time.sleep(.5); st("X bar dragged"); cap("6z")
clk(700,697,.4); typ("800"); typ("ENTER"); st("800 again")
clk(130,1002,1.5); show("open after BACK",o.is_open(r),exact())
o.open_options(r,"controls"); time.sleep(1); st("reopened"); rows(); cap("6r")
g.run("call static:UnityEngine.Screen SetResolution 1366 768 false","wait 2")
k=768/1080.; clk(126*k,983*k); r.shot("small"); show("ALL DEVICES off picture")
clk(126*k,983*k); r.shot("small2"); 
g.run("call static:UnityEngine.Screen SetResolution 1920 1080 false","wait 2"); st("size back")
sheet("s6","6x0","6x5","6y6","6y5","6z","6r"); said(m,"OptionMenus: |\\[Warning|\\[Error|Exception")
