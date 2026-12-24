"""proxy.py : 5095 = own categories and boards; everything else goes to the throwaway local site on 5096"""
import http.server,urllib.request,urllib.parse,urllib.error,socketserver,time
def cat(i,n,src,extra=""): return "[category]\nid = %s\nname = %s\nversion = 3\nstatus = published\ndifficulty = any\ncreative = any\nmultiplayer = any\nspawn = planecrashPos14\nstart = newgame\nclock = control\nend = event cave-enter\nantisplice = on\namber = accepted\nfeature bridge = allowed\nbanned = The explosives glitch\nbanned = Loading a save made before the run\n%ssrc = %s\n\n"%(i,n,extra,src)
rules="".join("rule = -Test rule number %d, long enough to take a good part of the line it stands on in the menu\n"%k for k in range(1,9))
CATS=cat("test-any","Test Any%","cat1test/val1test",rules)+cat("test-hundred","Test 100%","cat1test/val2test","rule = -One rule\n")+cat("e2e-new-game","Test: new game (e2e)","cat1test/val3test")
T0=1797000000000
def sp(t,k): return ";".join(str(int(t*f)) for f in ((.2,.45,.7,1) if k%4 else (.22,.4,.75,1)))
def run(rk,i,rid,t,name,day): return "%s|a-%016d|%s|%d|%d|%s|green|%s|%s"%(rk,i,rid,t,T0+day*86400000,rk,sp(t,i),name)
def board(cid,q):
    d=q.get("difficulty",["-"])[0] or "-"; v=q.get("view",["top"])[0]; r=q.get("runner",[""])[0]; o=["forest-category-board 1"]
    n=30 if cid=="test-any" and d in("-","Normal","normal","any") else 4 if cid=="test-any" else 2
    rows=[]
    for k in range(1,n+1):
        t=600000+k*7321; day=(k*7)%40
        if k==25 and r: rows.append((day,"run|"+run(k,k,r,t,"Test runner",day),t))
        elif k in(2,5) and "speedrun" in q: rows.append((day,"src|%d|r-%016d|%d|2026-1%d-05|srcrun%d|https://www.speedrun.com/The_Forest/run/srcrun%d|SrcRunner%d"%(k,k,t,k%3,k,k,k)+("\ntool|"+run("-",100+k,"r-%016d"%k,t+30000,"SrcRunner%d"%k,day) if k==2 else ""),t))
        else: rows.append((day,"run|"+run(k,k,"r-%016d"%k,t,"Runner%02d"%k,day),t))
    if v=="recent": rows.sort(key=lambda a:-a[0])
    if v=="mine": rows=[x for x in rows if r and r in x[1]]
    o.append("board|%s|%s|%s|%d|planecrashPos14"%(cid,d,v,n))
    if r and n>=25: o.append("you|"+run(25,25,r,600000+25*7321,"Test runner",15))
    return "\n".join(o+[x[1] for x in rows])+"\n"
class H(http.server.BaseHTTPRequestHandler):
    def out(s,c,b,t="text/plain; charset=utf-8"): s.send_response(c); s.send_header("Content-Type",t); s.send_header("Content-Length",str(len(b))); s.end_headers(); s.wfile.write(b)
    def go(s):
        u=urllib.parse.urlsplit(s.path); p=u.path.split("/"); print(time.strftime("%H:%M:%S"),s.command,u.path,"?"+u.query if "token" not in u.query.lower() else "",flush=True)
        if u.path=="/api/categories.txt": return s.out(200,CATS.encode())
        if u.path.endswith("/board.txt") and p[2]=="categories": return s.out(200,board(p[3],urllib.parse.parse_qs(u.query)).encode())
        n=int(s.headers.get("Content-Length") or 0); d=s.rfile.read(n) if n else None
        q=urllib.request.Request("http://127.0.0.1:5096"+s.path,data=d,method=s.command,headers={k:v for k,v in s.headers.items() if k.lower() not in("host","connection","content-length")})
        try: a=urllib.request.build_opener(urllib.request.ProxyHandler({})).open(q,timeout=20); s.out(a.status,a.read(),a.headers.get("Content-Type","text/plain"))
        except urllib.error.HTTPError as e: s.out(e.code,e.read(),e.headers.get("Content-Type","text/plain"))
    do_GET=do_POST=do_PUT=do_DELETE=go
    def log_message(s,*a): pass
class S(socketserver.ThreadingMixIn,http.server.HTTPServer): daemon_threads=True
if __name__=="__main__": S(("127.0.0.1",5095),H).serve_forever()
