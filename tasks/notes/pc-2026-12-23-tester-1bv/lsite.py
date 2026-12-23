"""lsite.py <checkout> <port>: a throwaway local site with one published new-game category; its random admin token goes to ../../ltok.txt"""
import os,sys,secrets,subprocess,time,urllib.request
W,P=sys.argv[1],sys.argv[2]; S=os.path.join(W,"site","ForestSite"); H=os.path.abspath(os.path.join("..","..")); tok=secrets.token_hex(16); open(os.path.join(H,"ltok.txt"),"w").write(tok)
e={k:v for k,v in os.environ.items() if not k.startswith("FOREST_")}; d=os.path.join(H,"ldata"); os.makedirs(d,exist_ok=True); e.update(HTTPS_PROXY="http://127.0.0.1:9",HTTP_PROXY="http://127.0.0.1:9",NO_PROXY="127.0.0.1,localhost",FOREST_DATA=d,FOREST_SRC_SYNC="off",FOREST_ADMIN_TOKEN=tok)
p=subprocess.Popen(["dotnet",os.path.join(S,"bin","Release","net10.0","ForestSite.dll"),"--urls","http://127.0.0.1:"+P],cwd=S,env=e,stdout=open(os.path.join(H,"lsite.log"),"w"),stderr=subprocess.STDOUT,creationflags=0x208)
open(os.path.join(H,"lsite.pid"),"w").write(str(p.pid)); b="http://127.0.0.1:"+P
for _ in range(60):
    try: urllib.request.urlopen(b+"/",timeout=2); break
    except Exception: time.sleep(.5)
t="[category]\nid = e2e-new-game\nname = Test: new game (e2e)\nversion = 0\nstart = newgame\ndifficulty = any\ncreative = any\nstatus = published\nsrc = cat1test/val1test\nfeature bridge = allowed\nend = event cave-enter\n"
sys.path.insert(0,os.path.join(W,"scripts"))
import importlib; m=importlib.import_module("site-smoke"); t+="clock = control\n"
r=urllib.request.Request(b+"/api/admin/categories/e2e-new-game",data=t.encode(),method="PUT"); r.add_header("X-Admin-Token",tok); r.add_header("Content-Type","text/plain")
try: x=urllib.request.urlopen(r); print(x.status,x.read()[:200])
except urllib.error.HTTPError as x: print(x.code,x.read()[:300])
