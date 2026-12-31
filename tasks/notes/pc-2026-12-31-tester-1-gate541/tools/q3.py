exec(open("C:/ForestCopies/t144/tools/A.py").read())
m=r.mark(); ME="static:TheForest.Utils.LocalPlayer"
def yaw(): 
    q=g.run("get %s MainRotator.targetAngles"%ME,"get %s MainRotator.followAngles"%ME,"get %s Transform.eulerAngles"%ME,"get %s CamRotator.targetAngles"%ME,errors_ok=True); return [last(x) for x in q]
def spin(dx,dy=0,n=1):
    a=yaw(); si("move",.3,n,dx,dy,.01); time.sleep(.6); show("  move",dx*n,dy*n,"before",a,"after",yaw())
show("in pause menu:"); o.open_options(r,"controls"); time.sleep(1); show(exact(),text()); cap("t1"); rows()
clk(700,487,.4); typ("7.5"); typ("ENTER"); time.sleep(.4); clk(150,697,.5); r.shot("tlabel"); typ("ESC"); time.sleep(.5); show("open after label click + ESC",o.is_open(r))
if o.is_open(r): cap("t2")
o.shut(r); g.run("tab close","wait 1"); show("in game",e2e.in_game(g),"menu",o.seen(r,o.PAUSE_MENU+"Panel - Main"),exact())
r.shot("t3a"); show("7.5 cm at 800 DPI = 2362 counts"); spin(2362); r.shot("t3b"); spin(-2362); spin(1181); spin(-1181)
sheet("st","t1","t2")
said(m,"OptionMenus: |\\[Warning|\\[Error|Exception"); show(r.folder)
