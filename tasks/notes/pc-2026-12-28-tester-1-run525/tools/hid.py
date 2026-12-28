# hid.py K : paused while the tab is hidden, three times: the picture right after, after 3 s, and after a step on and back to the same number
from cmplib import *; from PIL import Image
U="https://forest.deter.cloud/compare?a=poWDZB7FphM&b=RUeF_tmoKoQ"
W=lambda n,p={}: f.cmd("WebDriver:"+n,p)
key=lambda k,c: f.js("document.body.dispatchEvent(new KeyboardEvent('keydown',{key:'%s',code:'%s',bubbles:true}))"%(k,c))
def st(tag):
    s=[num(x) for x in shown()]; r=[fr(i,"const v=document.querySelector('video'),l=window.__r[window.__r.length-1]; return [v.currentTime*60,l?l[0]*60:-1,v.paused,v.seeking,v.readyState,document.visibilityState,window.__r.length]") for i in (0,1)]
    print("  %-28s"%tag,s,[["%.1f"%x if isinstance(x,float) else x for x in q] for q in r],flush=True); return s
def ev(): print("   events",[fr(i,"const s=window.__s.splice(0); return s.slice(-9).map(e=>e[0]+' '+(e[1]*60).toFixed(1)+' @'+e[2])") for i in (0,1)])
def off(): return [round(fr(i,"const l=window.__r[window.__r.length-1]; return l?l[0]*60:-1")-num(shown()[i]),2) for i in (0,1)]
try:
    W("Navigate",{"url":U}); time.sleep(7); fr(0,REC); fr(1,REC); key("ArrowRight","ArrowRight"); time.sleep(1)
    main=W("GetWindowHandle"); new=W("NewWindow",{"type":"tab"}); h=new["handle"]
    R=[]
    for n in range(4):
        W("SwitchToWindow",{"handle":main,"focus":True}); play(); time.sleep(.6)
        W("SwitchToWindow",{"handle":h,"focus":True}); W("SwitchToWindow",{"handle":main,"focus":False}); time.sleep(4+.3*n); print(n+1,f.js("return document.visibilityState")); [fr(i,"window.__s.length=0") for i in (0,1)]
        key(" ","Space"); 
        for k in range(3): time.sleep(.7); st("hidden, %.1f s after pause"%((k+1)*.7))
        ev(); W("SwitchToWindow",{"handle":main,"focus":True}); time.sleep(.5); s=st("shown"); R.append((n+1,"0.5 s",off())); f.shot(O+"h%d-a.png"%n); time.sleep(1.5); st("shown 2 s"); R.append((n+1,"2 s",off())); f.shot(O+"h%d-b.png"%n)
        key(".","Period"); time.sleep(.8); key(",","Comma"); time.sleep(.8); s2=st("a frame on and back"); f.shot(O+"h%d-c.png"%n)
    print("picture minus number, A and B:"); [print(" ",r) for r in R]
finally: f.close()
