from ob import *
m=t.log.mark()
R(probe("Stand",-179.5,1015.6,217.8),"wait 1","axis Vertical 1 3","wait 1.2","press Take","wait .8","press Take","wait .8","press Take","wait 5","shot c4")
time.sleep(8); print("\n".join(l[:420] for l in t.log.since(m).splitlines() if re.search(r"Game event|Replay|Run mode|Attempts|Upload|upload|sent",l)))
sheet(["c4"],1)
