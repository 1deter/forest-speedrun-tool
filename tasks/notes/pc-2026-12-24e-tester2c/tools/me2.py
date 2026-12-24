"""me2.py: T-2250 3 to 5: no blur in the world, bar timing after a replay key, lines, third person, F2, the run's end"""
from me import *; import subprocess
key=lambda k:subprocess.run([sys.executable,str(lib.R)+"/scripts/sendinput.py","key","0",k,"0.06"],capture_output=True,text=True)
U="set %s %s._tuck._until 0"%(P,M); m=t.log.mark(); watch()
print("3 world"); show(R_(*to(17),"wait .4",TG,"wait .5",*to(36.99,"true"),"wait 1",shot("d_own"),TG,"wait .6",BL,AL,shot("d_back")))
print("4 key, own menu"); R_(*to(1.2,"true"),"wait .5",U,"wait .6",shot("e_tucked")); key("02"); key("02")
show(R_(AL,shot("e_key"),TG,"wait .8",shot("e_own"),"wait 4",TG,AL,shot("e_closed"),"wait 1",AL,"wait 1",AL,"wait 1.6",AL,shot("e_later")))
print("5 third person"); R_("set %s %s._camView ThirdPerson"%(P,M),"wait .5",TG,"wait .7",shot("f_own3"),TG,"wait .5",shot("f_back3"),"set %s %s._camView FirstPerson"%(P,M),"wait .4")
print("5 F2"); R_("tab practice","wait .8",shot("g_f2"),"tab close","wait .5",shot("g_back"))
print("4 end"); show(R_(*to(44.70),"wait 1.5",TG,"wait .7",shot("h_own"),TG,"wait 4.5",AL,shot("h_later")))
print("on",G.get(P,M+"._camOn")); sheet("me2.jpg",w=560,c=4)
print("\n".join(l[25:240] for l in t.log.since(m).splitlines() if "Bridge #" not in l and re.search("xception|currentScheme|failed|own things run",l)))
