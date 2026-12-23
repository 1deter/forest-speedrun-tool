"""win.py: my window at the top left, 1280x720 client, shared size values put back"""
import start3 as s,act,subprocess,sys
act.run("size 1280 720")
for h,t in s.wins(act.pid): s.u.SetWindowPos(h,1,0,0,0,0,0x11)
subprocess.run([sys.executable,"regback.py"],capture_output=True)
