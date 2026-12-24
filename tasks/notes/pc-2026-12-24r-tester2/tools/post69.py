"""post69.py <segment id>: its newest run file to the local site on 5086, as another runner"""
import sys,re,json,secrets,urllib.request as u,subprocess,glob,os
B="http://127.0.0.1:5086"; I=sys.argv[1]; C="C:/ForestCopies/2/BepInEx/config/ForestOverlay/"
def post(p,b,tok=None,ct="application/json"):
    r=u.Request(B+p,data=b.encode(),method="POST"); r.add_header("Content-Type",ct)
    if tok: r.add_header("Authorization","Bearer "+tok); r.add_header("X-Runner-Token",tok)
    try: x=u.urlopen(r); return x.status,x.read().decode()
    except u.HTTPError as e: return e.code,e.read().decode()[:400]
out=sys.argv[2]
t=open(out,encoding="utf-8").read(); rid="r-"+secrets.token_hex(8)
print("\n".join(l[:120] for l in t.splitlines() if re.match(r"(e|runner|anchor)\|",l))[:3500])
t=re.sub(r"(?m)^runner\|.*$","runner|%s|Tester"%rid,t)
z=[x for x in open(C+"segments/zz.txt",encoding="utf-8").read().split("[segment]") if re.search(r"id *= %s\n"%I,x)][0]
s,x=post("/api/register",json.dumps({"runner":rid,"name":"Tester"})); print("register",s); print(post("/api/runs","ForestOverlay segment 1\nexported = now\nplugin   = test\n\n[segment]"+z.rstrip()+"\n\n[attempt]\n"+t,json.loads(x)["token"],"text/plain"))
