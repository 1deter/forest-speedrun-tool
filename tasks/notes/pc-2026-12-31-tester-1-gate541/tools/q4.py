exec(open("C:/ForestCopies/t144/tools/A.py").read())
ME="static:TheForest.Utils.LocalPlayer"
def yaw(): return [last(x) for x in g.run("get %s MainRotator.targetAngles"%ME,"get %s Transform.eulerAngles"%ME,"get %s CamRotator.targetAngles"%ME,errors_ok=True)]
def spin(dx,dy=0):
    a=yaw(); si("move",.3,1,dx,dy,.01); time.sleep(.6); show("  move",dx,dy,"before",a,"after",yaw())
spin(0,1000); spin(0,-1000)
o.open_options(r,"controls"); time.sleep(.6)
clk(700,697,.4); typ("400"); typ("ENTER"); clk(700,487,.4); typ("30.0"); typ("ENTER"); time.sleep(.4); show(exact(),text()); cap("t4")
clk(150,697,.4); cap("t5"); r.shot("tlabel"); o.shut(r); g.run("tab close","wait 1")
show("30 cm at 400 DPI = 4724 counts"); spin(4724); spin(-4724); r.shot("t3a"); sheet("st","t1","t4","t5")
