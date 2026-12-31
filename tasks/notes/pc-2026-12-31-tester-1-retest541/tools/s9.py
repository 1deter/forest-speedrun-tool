exec(open("C:/ForestCopies/t145/tools/A.py").read())
def st(w): show(w,exact(),text(),"joined",o.of(r,"_sensJoined"))
m=r.mark()
st("title, new start")
o.open_options(r,"display"); 
g.run('call "%s" GameObject.SendMessage OnClick'%(o.root(r)+o.ROOM+"Display/"+o.TABS["controls"][1]),"shot q1a","shot q1b","wait 0.1","shot q1c",errors_ok=True); time.sleep(1); st("CONTROLS up")
for n in "abc": show(n,(e2e.BRIDGE/("q1%s.png"%n)).exists())
cap("q1"); 
clk(130,1002,1.5); show("open",o.is_open(r)); st("BACK")
g.run('call "%sPanel - Main/Button - Options" GameObject.SendMessage OnClick'%o.TITLE_MENU,"shot q2a","shot q2b","shot q2c","wait 0.2","shot q2d",errors_ok=True); time.sleep(.8); st("reopened"); cap("q2")
clk(700,487,.4); typ("7.5"); typ("ENTER"); time.sleep(.4); st("7.5 typed into X"); cap("q3")
for n in ("q1a","q1b","q1c","q2a","q2b","q2c","q2d"):
    p=e2e.BRIDGE/(n+".png")
    if p.exists(): Image.open(p).convert("RGB").crop((80,100,760,930)).resize((510,622)).save("C:/ForestCopies/t145/out/c-%s.png"%n)
sheet("sq1","q1a","q1b","q1c","q2a","q2b","q2c","q2d"); sheet("sq2","q1","q2","q3"); said(m,"OptionMenus: |\\[Warning|\\[Error|Exception")
clk(130,1002,1.5)
