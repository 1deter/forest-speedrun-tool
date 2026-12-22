"""site5.py: local site on 5093 with its own data and throwaway tokens (kept in x3/site/*.tok, never printed); the e2e category and one runner"""
import subprocess,os,time,secrets,json,urllib.request as U
S=r"C:\ForestCopies\x3\site"; B="http://127.0.0.1:5093"
def tok(n,mk=None):
    p=os.path.join(S,n+".tok")
    if mk is not None: open(p,"w").write(mk)
    return open(p).read().strip() if os.path.exists(p) else None
def req(m,p,body=None,h={}):
    r=U.Request(B+p,method=m,data=body.encode() if body is not None else None,headers={"User-Agent":"local-test",**h})
    with U.urlopen(r,timeout=15) as x: return x.status,x.read().decode()
if __name__=="__main__":
    adm=tok("admin") or tok("admin",secrets.token_hex(16))
    env={k:v for k,v in os.environ.items() if not k.upper().startswith("FOREST_")}
    env.update(FOREST_DATA=S+r"\data",FOREST_ADMIN_TOKEN=adm,FOREST_SRC_SYNC="off")
    p=subprocess.Popen([S+r"\bin\ForestSite.exe","--urls",B],cwd=os.path.abspath(r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\elegant-shtern-a32942\site\ForestSite"),env=env,stdout=open(S+r"\site.log","w"),stderr=subprocess.STDOUT,creationflags=0x8)
    open(S+r"\pid.txt","w").write(str(p.pid))
    for _ in range(40):
        try: req("GET","/api/categories.txt"); break
        except Exception: time.sleep(.5)
    t="[category]\nid = e2e-new-game\nname = Test: new game (e2e)\nstatus = published\ndifficulty = normal\ncreative = any\nmultiplayer = any\nstart = newgame\nantisplice = on\namber = accepted\n"
    print("category",req("PUT","/api/admin/categories/e2e-new-game",t,{"X-Admin-Token":adm}))
    if not tok("runner"):
        rid="r-"+secrets.token_hex(8); s,b=req("POST","/api/register",json.dumps({"runner":rid,"name":"tester"}),{"Content-Type":"application/json"})
        tok("rid",rid); tok("runner",json.loads(b)["token"]); print("registered",s)
    print(req("GET","/api/categories.txt")[1][:900])
