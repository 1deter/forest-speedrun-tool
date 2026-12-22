"""waitalone.py: ends when the alone lock was taken and freed again, or after 25 min if never taken"""
import subprocess,sys,time
t0=time.time(); seen=False
while True:
    o=subprocess.run([sys.executable,"scripts/loop.py","lock","status"],capture_output=True,text=True).stdout
    held=any(l.startswith("alone:") and "free" not in l for l in o.splitlines()); seen|=held
    if seen and not held: print("alone taken and freed after %.0f s"%(time.time()-t0)); break
    if not seen and time.time()-t0>1500: print("never taken in 25 min"); break
    if time.time()-t0>5400: print("still held after 90 min"); break
    time.sleep(10)
print(o)
