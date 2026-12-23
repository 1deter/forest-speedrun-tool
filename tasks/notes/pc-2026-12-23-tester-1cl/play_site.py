"""play_site.py: opens the spot page in a headless Edge of its own, presses Play, reads the time each second, then the errors"""
import subprocess,socket,os,json,struct,base64,time,urllib.request as U
S=os.path.dirname(os.path.abspath(__file__))
p=subprocess.Popen([r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe","--headless=new","--remote-debugging-port=9377","--user-data-dir="+S+r"\edge","--no-first-run","--window-size=1200,1100","about:blank"])
for _ in range(40):
    time.sleep(.3)
    try: t=[x for x in json.load(U.urlopen("http://127.0.0.1:9377/json")) if x["type"]=="page"][0]; break
    except Exception: pass
s=socket.create_connection(("127.0.0.1",9377)); s.settimeout(45)
s.sendall(("GET %s HTTP/1.1\r\nHost: 127.0.0.1:9377\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Key: %s\r\nSec-WebSocket-Version: 13\r\n\r\n"%(t["webSocketDebuggerUrl"].split("9377",1)[1],base64.b64encode(os.urandom(16)).decode())).encode())
f=s.makefile("rb")
while f.readline().strip(): pass
n=0; E=[]
def rcv():
    d=b""
    while 1:
        a,b=f.read(2); l=b&127; l=struct.unpack(">H",f.read(2))[0] if l==126 else struct.unpack(">Q",f.read(8))[0] if l==127 else l
        d+=f.read(l)
        if a&128: return json.loads(d)
def c(m,**k):
    global n; n+=1; d=json.dumps(dict(id=n,method=m,params=k)).encode(); L=len(d)
    s.sendall(b"\x81"+(bytes([128|L]) if L<126 else bytes([254])+struct.pack(">H",L))+b"\0\0\0\0"+d)
    while 1:
        r=rcv()
        if r.get("id")==n: return r.get("result")
        if r.get("method") in("Runtime.exceptionThrown","Log.entryAdded"): E.append(str(r["params"])[:250])
ev=lambda x:c("Runtime.evaluate",expression=x,returnByValue=True)["result"].get("value")
for m in("Runtime","Log","Page"): c(m+".enable")
c("Page.navigate",url="http://127.0.0.1:8791/spot/s-28a000000008"); time.sleep(3.5)
B="document.querySelector('button.play')"; T=lambda:ev("document.querySelector('input[type=range],[role=slider]').getAttribute('aria-valuetext')+' '+%s.getAttribute('aria-label')"%B)
ev(B+".click()"); o=[]
for i in range(8): time.sleep(1); o.append(T())
open(S+"/site.png","wb").write(base64.b64decode(c("Page.captureScreenshot")["data"]))
time.sleep(22); o.append(T()); print(o,"errors",E)
try: c("Browser.close")
except Exception: pass
p.wait(10)
