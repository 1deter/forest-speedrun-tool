from recl import *
import subprocess
MP="static:TheForest.Utils.Input mousePosition"
def gpos(): return [float(x) for x in re.findall(r"-?[\d.]+",G(MP))][:2]
def goto(x,y):
    """game cursor to client x,y (from the top) with relative moves; never presses anything"""
    centre()
    for _ in range(30):
        a=gpos(); dx,dy=x-a[0],(1080-y)-a[1]
        if abs(dx)<14 and abs(dy)<10: return a
        I.mouse(int(max(-60,min(60,dx*goto.k))),int(max(-60,min(60,-dy*goto.k))),0,1); time.sleep(.03); centre(); time.sleep(.02)
    return a
goto.k=.5
def gclick(): centre(); safe(); I.mouse(0,0,0,2); time.sleep(.06); I.mouse(0,0,0,4); time.sleep(.3)
if __name__=="__main__":
    key("21"); time.sleep(2); a=gpos(); I.mouse(-40,-40,0,1); time.sleep(.1); b=gpos(); print(a,b); print("at",goto(590,350)); S("gc0",w=640); gclick(); time.sleep(.6); S("gc1",w=640); key("21"); time.sleep(1.5)
    subprocess.run([sys.executable,"sh.py","gc","2","600","gc0","gc1"])
