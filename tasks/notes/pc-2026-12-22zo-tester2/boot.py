"""boot.py [slot]: starts copy 2 (Dev build), loads the slot, spots, probe; prints times"""
import subprocess,sys,time,b
t0=time.time(); r=subprocess.run([sys.executable,"mcp.py","game","action=launch"],capture_output=True,text=True).stdout; print("launch %.0f s"%(time.time()-t0),r[:200])
print(subprocess.run([sys.executable,"load.py"]+sys.argv[1:],capture_output=True,text=True).stdout[-300:],"%.0f s"%(time.time()-t0))
