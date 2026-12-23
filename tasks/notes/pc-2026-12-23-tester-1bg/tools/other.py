"""other.py <run file .gz> <runner name> [new spot id] [new spot name]: posts that run to the local site as another runner"""
import sys,gzip,re,json,secrets,urllib.request as u
B="http://127.0.0.1:8791"
def post(p,b,tok=None,ct="application/json"):
    r=u.Request(B+p,data=b.encode(),method="POST"); r.add_header("Content-Type",ct)
    if tok: r.add_header("Authorization","Bearer "+tok); r.add_header("X-Runner-Token",tok)
    try: x=u.urlopen(r); return x.status,x.read().decode()
    except u.HTTPError as e: return e.code,e.read().decode()[:300]
t=gzip.open(sys.argv[1],"rt",encoding="utf-8").read(); rid="r-"+secrets.token_hex(8); nm=sys.argv[2]
if "--show" in sys.argv: print("\n".join(l[:110] for l in t.splitlines()[:26])); raise SystemExit
sid=sys.argv[3] if len(sys.argv)>3 else "zzo"; sn=sys.argv[4] if len(sys.argv)>4 else "zz online"
t=re.sub(r"(?m)^runner\|.*$","runner|%s|%s"%(rid,nm),t); t=re.sub(r"(?m)^anchor\|.*$","anchor|"+sid,t)
seg="ForestOverlay segment 1\nexported = now\nplugin   = test\n\n[segment]\nid       = %s\nname     = %s\ncategory = zz\nspawn    = 428.00 78.48 -4.00 180 0\nstart    = event first-input\nend      = zone 428.00 78.40 -14.00 2.50\nsplit    = Finish\n\n[attempt]\n"%(sid,sn)
s,x=post("/api/register",json.dumps({"runner":rid,"name":nm})); print("register",s); print(post("/api/runs",seg+t,json.loads(x)["token"],"text/plain"))
