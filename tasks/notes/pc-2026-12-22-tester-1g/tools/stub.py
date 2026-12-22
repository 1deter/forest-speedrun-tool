"""stand-in site: one board with a rival's run and the runner's own"""
from http.server import *
from urllib.parse import urlparse,parse_qs
class H(BaseHTTPRequestHandler):
    def do_GET(s):
        u=urlparse(s.path); v=parse_qs(u.query).get("view",["top"])[0]; print(s.path[:120],flush=True)
        own="2|a-0000000000000001|r-f4d6f67f067a4ce7|700000|1766000000000|2|green||Deter"
        riv="run|1|a-0000000000000002|r-00000000000000aa|650000|1766000000000|1|green||Rival\n"
        if u.path=="/api/categories/e2e-new-game/board.txt":
            b="forest-category-board 1\nboard|e2e-new-game|-|%s|2|-\nyou|%s\n%srun|%s\n"%(v,own,"" if v=="mine" else riv,own); c=200
        elif u.path.startswith("/api"): b="";c=404
        else: b="test page";c=200
        b=b.encode(); s.send_response(c); s.send_header("Content-Type","text/plain"); s.send_header("Content-Length",str(len(b))); s.end_headers(); s.wfile.write(b)
    do_POST=lambda s:(print("POST",s.path,flush=True),s.send_error(404))
    log_message=lambda *a:None
ThreadingHTTPServer(("127.0.0.1",5084),H).serve_forever()
