from h import *
k=2; p=os.path.getsize(q.LOG)
click(895*k,511*k); time.sleep(.8); click(1254,489)
t0=time.time()
while time.time()-t0<55 and not log(p,r"attempt.*started"): time.sleep(1)
print("\n".join(log(p,"Run mode|xception")[-4:])); time.sleep(3); S("Y1",w=960); key("3C"); time.sleep(1.2); S("Y2",w=960)
if OPEN()=="False": print("F2 did not open"); key(ESC); time.sleep(1); S("Y2b",w=960)
R(["tab runs","wait .8"]); click(150*k,237*k); click(517*k,427*k); time.sleep(.4); S("Y3",w=960)
import subprocess; subprocess.run([sys.executable,"sh.py","Y_all","2","640","Y1","Y2","Y3"])
