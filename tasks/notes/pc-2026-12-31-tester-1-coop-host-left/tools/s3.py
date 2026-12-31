from leave import *
print("host spawn picked:",h.run("call %sSetSpawn planecrashPos1"%RM)[0][0])
def rejoin():
    n=R.create(C,h,"HOST GAME is there"); leave(); b=j.log_size()
    j.do("wait 1","call %s AutoJoinAfterMPInvite.SetInvitedToGameId %s"%(C.TITLE,n)); R.join(C,j,b)
if __name__=="__main__": rejoin()
