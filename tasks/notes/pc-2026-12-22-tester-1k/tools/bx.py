from h import *
RES(1024,768); key("3C"); time.sleep(.6); S("bx0",w=1024)
RES(1920,1080); S("bx1",w=1024); RES(1024,768); S("bx2",w=1024); RES(1366,768); S("bx3",w=1024)
import subprocess; subprocess.run([sys.executable,"sh.py","bx_all","2","800","bx0","bx1","bx2","bx3"])
