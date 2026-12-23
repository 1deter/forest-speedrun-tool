"""upd.py: a local release on 8765 from ../upd/<version>; ../upd/mode.json {"v":..,"kbs":0,"assets":[..],"drop":false}, read at every request"""
import json,os,time,hashlib
from http.server import *
D=os.path.join("..","upd"); B="http://127.0.0.1:8765"
def mode(): return json.load(open(os.path.join(D,"mode.json")))
def rel(m):
    v=m["v"]; f=os.path.join(D,v)
    return {"tag_name":"v"+v,"name":"v"+v,"prerelease":True,"body":"## v%s\n\n- New: zz local test release.\n"%v,"assets":[{"name":n,"state":"uploaded","size":os.path.getsize(os.path.join(f,n)),"browser_download_url":"%s/releases/download/v%s/%s"%(B,v,n)} for n in m["assets"]]}
class H(BaseHTTPRequestHandler):
    def do_GET(s):
        m=mode(); p=s.path; c=200
        if p=="/releases/latest": b=json.dumps(rel(m)).encode()
        elif p.startswith("/releases?"): b=json.dumps([rel(m)]).encode()
        else:
            v,n=p.split("/")[-2][1:],p.split("/")[-1]; f=os.path.join(D,v,os.path.basename(n))
            if os.path.exists(f) and (n in m["assets"] or v!=m["v"]): b=open(f,"rb").read()
            else: c,b=404,b"Not Found"
        s.send_response(c); s.send_header("Content-Length",str(len(b))); s.end_headers(); t=time.time(); r=m.get("kbs",0); sl=(m.get("slow") or [""])
        try:
            if r and p.endswith(".dll") and any(x in p for x in sl):
                for i in range(0,len(b),r*256): s.wfile.write(b[i:i+r*256]); s.wfile.flush(); time.sleep(.25)
            else: s.wfile.write(b)
            e="ok"
        except OSError as x: e="broken "+type(x).__name__
        open(os.path.join(D,"log.txt"),"a").write("%s %s %d %d %.1fs %s\n"%(time.strftime("%H:%M:%S"),p,c,len(b),time.time()-t,e))
    log_message=lambda *a:None
ThreadingHTTPServer(("127.0.0.1",8765),H).serve_forever()
