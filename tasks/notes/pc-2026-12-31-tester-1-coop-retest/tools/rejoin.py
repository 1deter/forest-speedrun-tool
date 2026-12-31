# the teammate leaves the dead world by the game's own exit, then joins the host's new lobby: python rejoin.py <mark> [stay]
from lib import *
a=mark(sys.argv[1])
if not C.at_title(j):
    j.do("press Esc","wait 1"); print("teammate's view",j.get(LP,"Inventory.CurrentView"))
    pic(sys.argv[1]+"-esc",(j,))
    r=j.run("type MenuMain all")[0][0]; m=re.search(r"#-?\d+","\n".join(r)); print(r[:2])
    j.do("call %s MenuMain.OnExitMenu"%m.group(0))
    t=time.time(); C.until("teammate at the title",50,lambda:C.at_title(j)); print("teammate at the title after %.0f s"%(time.time()-t))
b=j.log_size(); n=C.until("the lobby's number",10,lambda:C.lobby_number(h))
j.do("wait 1","call %s AutoJoinAfterMPInvite.SetInvitedToGameId %s"%(C.TITLE,n))
R.join(C,j,b); say(j,a[1],n=14); marks(sys.argv[1]+"b"); pic(sys.argv[1]+"-joined")
