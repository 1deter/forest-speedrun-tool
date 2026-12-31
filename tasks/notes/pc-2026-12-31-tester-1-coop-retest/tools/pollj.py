# how long until the teammate leaves the host's world: python pollj.py <mark> <seconds>
from lib import *
a=mark(sys.argv[1]); end=time.time()+int(sys.argv[2]); t0=time.time()
while time.time()<end:
    if C.at_title(j): print(time.strftime("%H:%M:%S",time.gmtime()),"teammate at the title"); break
    time.sleep(2)
else: print(time.strftime("%H:%M:%S",time.gmtime()),"teammate still not at the title")
say(j,a[1],RX+"|Disconnect|disconnect|Bolt [sS]hut|LeaveActive|Title",12)
