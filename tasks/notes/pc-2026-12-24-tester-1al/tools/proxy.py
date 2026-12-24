"""proxy.py <port> <site port>: passes everything to the local site; answers board.txt itself for the categories in B"""
import sys,urllib.request,urllib.error,time
from http.server import *
from urllib.parse import urlparse,parse_qs
SITE="http://127.0.0.1:"+sys.argv[2]; B={"any","zz-alpha","zz-bravo"}
DAY=86400000; NOW=int(time.time()*1000)
NAMES="Alpha Bravo Charlie Delta Echo Foxtrot Golf Hotel India Juliet Kilo Lima".split()
BASE={"Peaceful":300000,"Normal":400000,"Hard":500000,"Creative":200000}
def board(cat,d,view):
    k=BASE.get(d.title(),350000) if cat=="any" else 3000
    rows=[]
    for i,n in enumerate(NAMES):
        t=k+i*(4321 if cat=="any" else 911)
        if i==1 and cat!="any": t=59996
        if i==1 and cat=="any": t=k+1996   # hundredths that round up
        sp=";".join(str(int(t*f)) for f in (.2,.45,.7,1))
        rows.append((t,i,n,sp))
    rows.sort(); o=[]
    lines=[(t,"run|%%d|a-%016x|r-%016x|%d|%d|%%d|green|%s|%s %s"%(0x100+i+k,0x4000+i,t,NOW-(i+1)*DAY,sp,n,d[:2] or "xx")) for t,i,n,sp in rows]
    lines+=[(k+2500,"src|%d|-|"+"%d|2026-11-0%d|y%07d|https://www.speedrun.com/theforest/run/y%07d|Srcrunner"%(k+2500,3,1,1)),
            (k+9000,"src|%d|r-0000000000004005|"+"%d|2026-10-12|y%07d|https://www.speedrun.com/theforest/run/y%07d|Foxtrot src\ntool|-|a-00000000000000f5|r-0000000000004005|%d|%d|-|green|%s|Foxtrot %s"%(k+9000,2,2,k+41000,NOW-DAY*9,";".join(str(int((k+41000)*f)) for f in (.2,.45,.7,1)),d[:2]))]
    lines.sort()
    if view=="mine": lines=[]
    for r,(t,l) in enumerate(lines,1): o.append(l%((r,)*(2 if l.startswith("run") else 1)))
    return "forest-category-board 1\nboard|%s|%s|%s|%d|-\n"%(cat,d or "-",view,len(lines))+"".join(x+"\n" for x in o)
class H(BaseHTTPRequestHandler):
    protocol_version="HTTP/1.1"
    def go(s):
        n=int(s.headers.get("Content-Length") or 0); body=s.rfile.read(n) if n else None
        u=urlparse(s.path); q=parse_qs(u.query); p=u.path.split("/")
        if s.command=="GET" and u.path.endswith("/board.txt") and u.path.startswith("/api/categories/") and p[3] in B:
            c,b,h=200,board(p[3],q.get("difficulty",[""])[0],q.get("view",["top"])[0]).encode(),[("Content-Type","text/plain; charset=utf-8")]
        else:
            r=urllib.request.Request(SITE+s.path,data=body,method=s.command)
            for k,v in s.headers.items():
                if k.lower() not in("host","content-length","connection","expect"): r.add_header(k,v)
            try: x=urllib.request.urlopen(r,timeout=60)
            except urllib.error.HTTPError as e: x=e
            c=x.status; b=x.read(); h=[(k,v) for k,v in x.headers.items() if k.lower() not in("transfer-encoding","content-length","connection","date","server")]
        print(s.command,s.path[:150],c,flush=True)
        s.send_response(c); [s.send_header(k,v) for k,v in h]
        if c!=304: s.send_header("Content-Length",str(len(b)))
        s.end_headers()
        if c!=304 and s.command!="HEAD": s.wfile.write(b)
    do_GET=do_POST=do_PUT=do_HEAD=do_DELETE=go
    def log_message(s,*a): pass
if __name__=="__main__": ThreadingHTTPServer(("127.0.0.1",int(sys.argv[1])),H).serve_forever()
