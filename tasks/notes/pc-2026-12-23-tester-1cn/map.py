"""map.py <tag>: door in and out; colours 3 s after each door and halfway in the fade; the map in the hand, pictures"""
import sys,os; sys.path.insert(0,os.path.abspath(r"..\t\tools")); os.chdir(r"..\t\tools"); from h import *
tag=sys.argv[1]; O=r"C:/Users/user/AppData/Local/Temp/claude/s/160515980672/scratchpad/mp/"; D=lambda n:"call static:Mp1 Dump %s%s_%s.txt"%(O,tag,n)
def door(n,walk):
    t=R((["tp 598.94 69.11 940.89 104","wait 4"] if n=="in" else [])+["axis Vertical %s"%walk[0],"wait %s"%walk[1],"press Take"]+sum([["wait .25","call static:Mp1 Dump %sx.txt"%O,"get static:TheForest.Utils.LocalPlayer IsInCaves"] for _ in range(12)],[])+["wait 3",D(n)],60)
    print(tag,n,re.findall(r'returned "(\d+ full, \d+ part)',t)[-14:],re.findall(r"IsInCaves = (\w)",t))
    key("32"); time.sleep(1.6); S("map_%s_%s"%(tag,n),None,640,.05); key("32"); time.sleep(1)
door("in",("1 2.5",2.7)); door("out",("-1 1.5",1.7))
