# real.py N : the live /compare with two real videos; picture (requestVideoFrameCallback) against the page's frame number
from cmplib import *
U="https://forest.deter.cloud/compare?a=poWDZB7FphM&b=RUeF_tmoKoQ"
W=lambda n,p={}: f.cmd("WebDriver:"+n,p)
def pause(how):
    if how=="button": f.click('[aria-label="Pause both"]')
    else: f.js("document.body.dispatchEvent(new KeyboardEvent('keydown',{key:' ',code:'Space',bubbles:true}))")
def check(tag):
    time.sleep(1.2); look(tag)
    for i in (0,1):
        n=num(shown()[i]); l=fr(i,"const l=window.__r[window.__r.length-1]; return l?l[0]:-1"); d=l*60-n
        RES.append((tag,"AB"[i],n,round(d,2))); print("     %s picture minus number: %+.2f frames"%("AB"[i],d),flush=True)
RES=[]
try:
    W("Navigate",{"url":U}); time.sleep(8); print(fr(0,REC),fr(1,REC),"signed out:",f.js("return document.body.innerText.includes('SIGN IN')"))
    f.shot(O+"open.png")
    main=W("GetWindowHandle"); 
    for n in range(4):
        play(); time.sleep(2.5+.37*n); pause("button" if n%2 else "space"); check("plain pause %d"%(n+1)); f.shot(O+"plain%d.png"%n)
    new=W("NewWindow",{"type":"tab"}); h=new["handle"] if "handle" in new else new
    for n in range(3):
        W("SwitchToWindow",{"handle":main,"focus":True}); play(); time.sleep(1)
        W("SwitchToWindow",{"handle":h,"focus":True}); time.sleep(1); 
        W("SwitchToWindow",{"handle":main,"focus":False}); v=f.js("return document.visibilityState"); time.sleep(8)
        if n==2:   # paused while hidden, then shown again
            pause("space"); time.sleep(1); print("paused while",f.js("return document.visibilityState"),shown()); W("SwitchToWindow",{"handle":main,"focus":True})
        else:
            W("SwitchToWindow",{"handle":main,"focus":True}); time.sleep(.5); pause("space")
        print("was",v,"now",f.js("return document.visibilityState")); check("hidden 9 s, %s %d"%("paused while hidden" if n==2 else "shown, paused",n+1)); f.shot(O+"hidden%d.png"%n)
    print("\n".join(map(str,RES))); bad=[r for r in RES if abs(r[3])>1.01]; print("over one frame apart:",bad or "none")
finally: f.close()
