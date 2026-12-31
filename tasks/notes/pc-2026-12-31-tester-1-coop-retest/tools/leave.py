from lib import *
def leave():
    if C.at_title(j): return
    j.do("press Esc","wait 1"); m=re.search(r"#-?\d+","\n".join(j.run("type MenuMain all")[0][0])); j.do("call %s MenuMain.OnExitMenu"%m.group(0))
    t=time.time(); C.until("teammate at the title",50,lambda:C.at_title(j)); print("teammate left by itself, at the title after %.0f s"%(time.time()-t))
