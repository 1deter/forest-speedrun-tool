"""launch_out.py [steam]: run in the terminal panel (outside the app): starts Steam, waits for its sign-in, then the game through Steam"""
import os,subprocess,time,winreg,sys
def g(k,n):
    try:
        with winreg.OpenKey(winreg.HKEY_CURRENT_USER,k) as q: return winreg.QueryValueEx(q,n)[0]
    except OSError: return 0
A=r"Software\Valve\Steam\ActiveProcess"
if "steam" in sys.argv:
    subprocess.Popen([r"C:\Program Files (x86)\Steam\steam.exe","-silent"])
    t=time.time()
    while time.time()-t<60 and not g(A,"ActiveUser"): time.sleep(.3)
    print("signed in after %.1f"%(time.time()-t))
print("Running",g(r"Software\Valve\Steam\Apps\242760","Running"),"pid",g(A,"pid"))
if "game" in sys.argv: time.sleep(3); os.startfile("steam://rungameid/242760"); print("asked")
if "first" in sys.argv:
    subprocess.Popen([r"C:\Program Files (x86)\Steam\steam.exe","-silent"])
if "exe" in sys.argv:
    time.sleep(3); D=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest"
    subprocess.Popen([D+r"\TheForest.exe"],cwd=D,env=dict(os.environ,SteamAppId="242760",SteamGameId="242760")); print("started")
if "mon" in sys.argv: sys.argv=["mon.py","60",r"C:\Users\user\AppData\Local\Temp\claude\s\499020143632\scratchpad\m_out3.log"]; exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),"mon.py")).read())
