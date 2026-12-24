"""cdp.py <url> <shot.png>: headless Edge over CDP with the standard library: space pressed, the replay clock read four times, console errors"""
import socket,base64,os,json,subprocess,urllib.request,time,sys,struct,tempfile,shutil
E=r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"; D=tempfile.mkdtemp()
p=subprocess.Popen([E,"--headless=new","--remote-debugging-port=9333","--user-data-dir="+D,"--window-size=1280,900","--no-first-run","about:blank"],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
try:
    for _ in range(40):
        try: t=[x for x in json.load(urllib.request.urlopen("http://127.0.0.1:9333/json")) if x["type"]=="page"][0]; break
        except Exception: time.sleep(.25)
    path=t["webSocketDebuggerUrl"].split("9333",1)[1]; s=socket.create_connection(("127.0.0.1",9333)); s.settimeout(20)
    s.sendall(("GET %s HTTP/1.1\r\nHost: 127.0.0.1:9333\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Key: %s\r\nSec-WebSocket-Version: 13\r\n\r\n"%(path,base64.b64encode(os.urandom(16)).decode())).encode())
    f=s.makefile("rb")
    while f.readline().strip(): pass
    er=[]; n=0
    def send(b):
        m=os.urandom(4); l=len(b); h=bytes([0x81])+(bytes([0x80|l]) if l<126 else bytes([0x80|126])+struct.pack(">H",l))
        s.sendall(h+m+bytes(c^m[i%4] for i,c in enumerate(b)))
    def recv():
        a=b""
        while 1:
            h=f.read(2); l=h[1]&127
            if l==126: l=struct.unpack(">H",f.read(2))[0]
            elif l==127: l=struct.unpack(">Q",f.read(8))[0]
            a+=f.read(l)
            if h[0]&0x80: return json.loads(a)
    def C(m,**k):
        global n; n+=1; send(json.dumps({"id":n,"method":m,"params":k}).encode())
        while 1:
            r=recv()
            if r.get("method")=="Runtime.exceptionThrown" or (r.get("method")=="Log.entryAdded" and r["params"]["entry"]["level"]=="error"): er.append(json.dumps(r["params"])[:200])
            if r.get("id")==n: return r.get("result",r)
    J=lambda e:C("Runtime.evaluate",expression=e,returnByValue=True)["result"].get("value")
    C("Runtime.enable"); C("Log.enable"); C("Page.enable"); C("Page.navigate",url=sys.argv[1]); time.sleep(4)
    T=lambda:J("JSON.stringify([performance.now()/1000, (document.querySelector('main').innerText.match(/\\d+:\\d\\d\\.\\d{3}/)||[''])[0], document.title])")
    print(T())
    for k in ("keyDown","keyUp"): C("Input.dispatchKeyEvent",type=k,key=" ",code="Space",windowsVirtualKeyCode=32,text=" " if k=="keyDown" else "")
    for _ in range(4): print(T()); time.sleep(2.5)
    print(T()); open(sys.argv[2],"wb").write(base64.b64decode(C("Page.captureScreenshot",format="png")["data"])); print("errors",er)
finally: p.terminate(); time.sleep(1); shutil.rmtree(D,True)
