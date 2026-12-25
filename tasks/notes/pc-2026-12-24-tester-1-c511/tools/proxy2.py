"""proxy.py <port> <site port>: passes everything to the local site; answers board.txt itself for the categories in B"""
import sys,urllib.request,urllib.error,time
from http.server import *
from urllib.parse import urlparse,parse_qs
SITE="http://127.0.0.1:"+sys.argv[2]; 
DAY=86400000; NOW=int(time.time()*1000)
NAMES="MossyLog Turtle_Run GreyHeron CannibalMain Lizard_TTV Raft Yew_Any SaplingFan Stick42 Axe_Skip Sledwood Flareer Birchbark Ropeburn Cavefish Tarp_Tent Lakeside Deadfall Pinecone_ Mudflat Squirrelly Duskrun Fernhollow Coldcreek".split()
F=(.052,.118,.177,.246,.309,.372,.437,.512,.589,.661,.734,.822,.911,1)
C={"any":(1431208,214,1661300,22),"all-story-items":(2214650,87,2588410,31),"glitchless":(3105320,142,None,0),"100":(9874110,36,None,0),"bathrobe":(61480,58,74250,19),"zz-alpha":(3000,24,None,0)}
import random
def splits(t,seed):
    r=random.Random(seed); f=[x+r.uniform(-.006,.006) for x in F[:-1]]; return [int(t*x) for x in f]
def times(cat):
    r=random.Random(cat); t=C[cat][0]; o=[]
    for i in range(len(NAMES)): o.append(t); t+=int(C[cat][0]*r.uniform(.002,.009))+r.randrange(997)
    return o
def board(cat,d,view):
    top,n,me,rank=C[cat]; T=times(cat); names=NAMES[:]; random.Random(cat+"n").shuffle(names) if cat!="any" else None
    o=[]; k=0; r=0
    for i,(t,nm) in enumerate(zip(T,names)):
        r=i+1
        if me and r>=rank: break
        if i in(2,8) and cat!="bathrobe": o.append("src|%d|-|%d|2026-10-%02d|y%06d|https://www.speedrun.com/theforest/run/y%06d|%s"%(r,t,9+i,i,i,nm)); continue
        o.append("run|%d|a-%016x|r-%016x|%d|%d|%d|green|%s|%s"%(r,0x100+i,0x4000+i,t,NOW-(3+i*5%47)*DAY,max(1,r-r//3),";".join(map(str,splits(t,cat+nm))),nm))
    y=""
    if me: y="you|%d|a-%016x|r-%016x|%d|%d|%d|green|%s|You\n"%(rank,0x900,0x4900,me,NOW-6*DAY,rank-3,";".join(map(str,splits(me,cat+"me"))))
    if view=="mine": o=[]
    if view=="recent": o=[l for l in o if l.startswith("run")]; o.sort(key=lambda l:-int(l.split("|")[5]))
    return "forest-category-board 1\nboard|%s|%s|%s|%d|%s\n"%(cat,d or "-",view,n,"planecrashPos14" if cat=="any" else "-")+y+"".join(x+"\n" for x in o)
B=set(C)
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
