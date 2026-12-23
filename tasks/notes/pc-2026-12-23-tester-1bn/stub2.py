"""stand-in site: one board with a rival's run and the runner's own"""
from http.server import *
from urllib.parse import urlparse,parse_qs
import os,time
OWN=os.environ.get("OWN","r-0000000000000001")
SPOTS=[("s-00000000aaa1","Rival plane sprint","Rival","r-00000000000000aa",31.4),("s-00000000aaa2","Rival cliff climb","Rival","r-00000000000000aa",52.0),("s-00000000bbb1","My own beach run","Deter",OWN,20.5)]
def seg(i,n): return "ForestOverlay segment 1\nexported = 2026-12-22 06:00:00\nplugin   = 0.24.488\n\n[segment]\nid       = %s\nname     = %s\ncategory = zz\nspawn    = 808.55 85.41 621.46 90.00 0.00\nstart    = zone 814.59 86.20 621.46 3.00\nend      = zone 861.34 86.64 618.83 3.00\n"%(i,n)
class H(BaseHTTPRequestHandler):
    def do_GET(s):
        u=urlparse(s.path); v=parse_qs(u.query).get("view",["top"])[0]; print(s.path[:120],flush=True)
        own="2|a-0000000000000001|r-0000000000000001|700000|1766000000000|2|green||Deter"
        riv="run|1|a-0000000000000002|r-00000000000000aa|650000|1766000000000|1|green||Rival\n"
        if u.path=="/api/categories/e2e-new-game/board.txt":
            b="forest-category-board 1\nboard|e2e-new-game|-|%s|2|-\nyou|%s\n%srun|%s\n"%(v,own,"" if v=="mine" else riv,own); c=200
        elif u.path=="/api/spots.txt":
            b="forest-spots 1\n"+"".join("spot|%s|3|%s|%s|%s\nowner|%s|%s\n"%(i,t,by,n,i,o) for i,n,by,o,t in SPOTS); c=200
        elif u.path.endswith("/board.txt"):
            b="forest-board 1\npb|901|r-00000000000000aa|5.592|5.592|Rival\n"; c=200
        elif u.path=="/api/runs/901/file":
            time.sleep(float(open("delay.txt").read()))
            b=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),"..","keep","zzt73","20261222_065306_5.592.run"),encoding="utf-8").read(); c=200
        elif u.path.startswith("/api/spots/"):
            x=[a for a in SPOTS if a[0]==u.path.split("/")[3]]; b=seg(x[0][0],x[0][1]) if x else ""; c=200 if x else 404
        elif u.path.startswith("/api"): b="";c=404
        else: b="test page";c=200
        b=b.encode(); s.send_response(c); s.send_header("Content-Type","text/plain"); s.send_header("Content-Length",str(len(b))); s.end_headers(); s.wfile.write(b)
    do_POST=lambda s:(print("POST",s.path,flush=True),s.send_error(404))
    log_message=lambda *a:None
ThreadingHTTPServer(("127.0.0.1",5084),H).serve_forever()
