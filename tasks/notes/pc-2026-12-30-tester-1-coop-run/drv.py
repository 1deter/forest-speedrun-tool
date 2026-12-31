# session driver over run_pair.py + coop-pair.py: python drv.py <scripts folder> <close|solo|hostfromgame|join|...>
import sys,os,re,time,importlib.util
d=os.path.abspath(sys.argv[1]); here=os.getcwd()
s=importlib.util.spec_from_file_location("rp",here+"/tasks/notes/T-2806-tools/run_pair.py"); R=importlib.util.module_from_spec(s); s.loader.exec_module(R)
R.CATEGORY+=R.CATEGORY.replace("coop-try","solo-try").replace("Co-op try","Solo try").replace("multiplayer = yes","multiplayer = no").join(["\n",""])
C=R.load(d); h,j=C.Side("host",r"C:\ForestCopies\2"),C.Side("join",r"C:\ForestCopies\3")
def launch(args,root): R.set_up(root); return C.launch_outside(args,root)
def logwait(side,mark,rx,sec):
    end=time.time()+sec
    while time.time()<end:
        m=re.search(rx,side.log_since(mark))
        if m: return m.group(0)[:300]
        time.sleep(0.5)
    return None
def say(side,mark,rx=r"Co-op run:|Run '|Run mode: (attempt|new|off)|Run start|New game start|xception|couldn't be started"):
    print("--- "+side.name)
    for l in side.log_since(mark).splitlines():
        if re.search(rx,l) and "Bridge #" not in l: print("   ",re.sub(r"\d{15,20}","<number>",l)[:300])
def create():
    S=C.SCREEN; q="CoopSteamNGUI._lobbySetupScreen."
    h.do("set %s %s_playerCountInput.value 2"%(S,q),"set %s %s_privateOnlyToggle.value true"%(S,q),"call %s CoopSteamNGUI.OnHostLobbySetup"%S)
    C.until("lobby",30,lambda:h.get("static:CoopLobby","IsInLobby")=="True"); return C.until("number",20,lambda:C.lobby_number(h))
