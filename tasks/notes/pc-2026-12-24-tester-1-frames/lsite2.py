import os,sys,secrets,subprocess,time,urllib.request,urllib.error
W=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\zen-lichterman-3970ca"; P="5085"; S=os.path.join(W,"site","ForestSite"); H=os.path.abspath(os.path.join("..","..")); tok=secrets.token_hex(16)
e={k:v for k,v in os.environ.items() if not k.startswith("FOREST_")}; d=os.path.join(H,"ldata"); os.makedirs(d,exist_ok=True); e.update(HTTPS_PROXY="http://127.0.0.1:9",HTTP_PROXY="http://127.0.0.1:9",NO_PROXY="127.0.0.1,localhost",FOREST_DATA=d,FOREST_SRC_SYNC="off",FOREST_ADMIN_TOKEN=tok)
p=subprocess.Popen(["dotnet",os.path.join(S,"bin","Release","net10.0","ForestSite.dll"),"--urls","http://127.0.0.1:"+P],cwd=S,env=e,stdout=open(os.path.join(H,"lsite.log"),"w"),stderr=subprocess.STDOUT,creationflags=0x208)
open(os.path.join(H,"lsite.pid"),"w").write(str(p.pid)); b="http://127.0.0.1:"+P
for _ in range(60):
    try: urllib.request.urlopen(b+"/",timeout=2); break
    except Exception: time.sleep(.5)
def put(i,name,extra):
    t="[category]\nid = %s\nname = %s\nversion = 0\ndifficulty = any\ncreative = no\nstatus = published\nstart = newgame\n%srule = Start a new game and finish it.\n"%(i,name,extra)
    r=urllib.request.Request(b+"/api/admin/categories/"+i,data=t.encode(),method="PUT"); r.add_header("X-Admin-Token",tok); r.add_header("Content-Type","text/plain")
    try: x=urllib.request.urlopen(r); print(i,x.status)
    except urllib.error.HTTPError as x: print(i,x.code,x.read()[:300])
put("any","Any%","src = cat1test/val1test\n"); put("all-story-items","All Story Items","src = cat2test/val2test\n"); put("glitchless","Glitchless","src = cat3test/val3test\n"); put("100","100%","src = cat4test/val4test\n")
put("bathrobe","Bathrobe%","clock = control\nend = event cave-enter\n")
q=subprocess.Popen([sys.executable,"proxy2.py","5086","5085"],stdout=open(os.path.join(H,"proxy.log"),"w"),stderr=subprocess.STDOUT,creationflags=0x208); open(os.path.join(H,"proxy.pid"),"w").write(str(q.pid))
