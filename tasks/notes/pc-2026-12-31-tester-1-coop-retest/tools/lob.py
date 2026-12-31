# CREATE LOBBY by the screen's own call, the teammate leaves the old world, joins: python lob.py <tag>
from leave import *
a=marks(sys.argv[1]+"l"); n=R.create(C,h,"HOST GAME is there"); print(logwait(h,a[0],r"LobbyCreated[^\n]*",5)); print(logwait(h,a[0],r"Co-op run: the lobby is open[^\n]*",8))
leave(); b=j.log_size(); j.do("wait 1","call %s AutoJoinAfterMPInvite.SetInvitedToGameId %s"%(C.TITLE,n)); R.join(C,j,b); print("errors in the host's log:",len(re.findall(r"\[Error",h.log_since(a[0]))))
