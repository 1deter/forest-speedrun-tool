"""gw.py: port 5084. categories.txt, spots.txt and spot files from ../gw; everything else to the real local site on 5085.
../gw/mode.txt: a line 'drop' = 503 for everything, 'noreg' = 503 for /api/register, 'nolog' ..."""
from http.server import *
import os,time,urllib.request,urllib.error,hashlib
D=os.path.join("..","gw"); f=lambda n:os.path.join(D,n)
def rd(n,d=""):
    try: return open(f(n),encoding="utf-8").read()
    except OSError: return d
class H(BaseHTTPRequestHandler):
    protocol_version="HTTP/1.0"
    def go(s):
        n=int(s.headers.get("Content-Length") or 0); body=s.rfile.read(n) if n else None; p=s.path.split("?")[0]; m=rd("mode.txt").split()
        t=time.strftime("%H:%M:%S"); c=None
        if "drop" in m or ("noreg" in m and p=="/api/register"): c,b,ct=503,b"","text/plain"
        elif "nobrowser" in m and "Mozilla" in s.headers.get("User-Agent",""): c,b,ct=200,b"local test page","text/plain"
        elif p=="/api/runner/src": c,b,ct=503,b"","text/plain"
        elif p=="/api/categories.txt" and os.path.exists(f("cats.txt")): c,b,ct=200,rd("cats.txt").encode(),"text/plain; charset=utf-8"
        elif p=="/api/spots.txt" and os.path.exists(f("spots.txt")): c,b,ct=200,rd("spots.txt").encode(),"text/plain; charset=utf-8"
        elif p.endswith("/foseg") and os.path.exists(f(p.split("/")[3]+".foseg")): c,b,ct=200,rd(p.split("/")[3]+".foseg").encode(),"text/plain; charset=utf-8"
        else:
            h={k:v for k,v in s.headers.items() if k.lower() in("content-type","authorization","if-none-match","content-encoding","user-agent")}
            try:
                r=urllib.request.urlopen(urllib.request.Request("http://127.0.0.1:5085"+s.path,data=body,method=s.command,headers=h),timeout=20); c,b,ct=r.status,r.read(),r.headers.get("Content-Type","text/plain")
            except urllib.error.HTTPError as e: c,b,ct=e.code,e.read(),e.headers.get("Content-Type") or "text/plain"
            except Exception as e: c,b,ct=502,str(e).encode(),"text/plain"
        if p=="/api/runner/signin": open(f("signin.txt"),"wb").write(b)
        s.send_response(c); s.send_header("Content-Type",ct); s.send_header("Content-Length",str(len(b))); s.end_headers(); s.wfile.write(b)
        with open(f("log.txt"),"a") as o: o.write("%s %s %s %d in %d out %d %s\n"%(t,s.command,s.path[:110],c,n,len(b),b[:90].decode("utf-8","replace").replace("\n"," ") if s.command!="GET" and "register" not in p and "signin" not in p and "rekey" not in p else ""))
    do_GET=do_POST=do_PUT=do_DELETE=go
    log_message=lambda *a:None
ThreadingHTTPServer(("127.0.0.1",5084),H).serve_forever()
