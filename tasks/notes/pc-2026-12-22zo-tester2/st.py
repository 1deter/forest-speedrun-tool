"""st.py <picture|-> [f2]: starts copy 2 (the launcher step in the background), waits for the plugin's last start-up line and the title, F2, picture"""
import subprocess,sys,time,os,re,win,key,click
L=r"C:\ForestCopies\2\BepInEx\LogOutput.log"
t0=time.time(); p=subprocess.Popen([sys.executable,"mcp.py","game","action=launch"],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
pat=re.compile(sys.argv[3] if len(sys.argv)>3 else r"module ready: gamefixes|ModAPI found|MODAPI")
ok=False
while time.time()-t0<90:
    time.sleep(1)
    if os.path.exists(L) and os.path.getmtime(L)>t0 and pat.search(open(L,"rb").read().decode("utf-8","replace")): ok=True; break
print("ready" if ok else "NOT READY","%.0f s"%(time.time()-t0)); time.sleep(9)
if len(sys.argv)>2 and sys.argv[2]=="f2": h,_=click.window(); key.key(h,0x71); time.sleep(1.2)
if sys.argv[1]!="-": win.shot(sys.argv[1])
p.kill()
