"""port 5086: one redirect to the local site's sign-in with the code the game asked for, so it is never printed"""
from http.server import *
import json
class H(BaseHTTPRequestHandler):
    def do_GET(s):
        if s.path!="/": s.send_response(404); s.end_headers(); return
        s.send_response(302); s.send_header("Location","http://127.0.0.1:5085/signin#"+json.load(open("../gw/signin.txt"))["code"]); s.end_headers()
    log_message=lambda *a:None
HTTPServer(("127.0.0.1",5086),H).serve_forever()
