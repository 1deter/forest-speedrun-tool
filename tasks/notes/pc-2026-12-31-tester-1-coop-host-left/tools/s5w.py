from lib import *
a=mark("s5"); end=time.time()+55; last=None
while time.time()<end:
    try: now=[(x.name,x.get(LP,"Inventory.CurrentView"),x.get("static:CoopLobby","IsInLobby"),bool(C.at_title(x))) for x in (h,j)]
    except C.Stopped as e: now=str(e)
    if now!=last: print(time.strftime("%H:%M:%S"),now); last=now
    if "True)" in str(now[0])+str(now[1]) and now[0][3] and now[1][3]: break
    time.sleep(3)
