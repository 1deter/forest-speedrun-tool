"""T-0399, no game: a valid hour-long run of over 4 MB to the local site, and read back. big.py <local base url>"""
import json,random,sys,time
sys.path.insert(0,"scripts"); import importlib.util
sp=importlib.util.spec_from_file_location("smoke","scripts/site-smoke.py"); S=importlib.util.module_from_spec(sp); sp.loader.exec_module(S)
base=sys.argv[1]; assert base.startswith("http://127.0.0.1:")
head=open(S.FIXTURE,encoding="utf-8").read().split("s|0.000")[0].replace("duration|12.500","duration|3600.000").replace("splits|6.250","splits|1800.000").replace("s-5a0ce0000001","s-5a0ce0000399").replace("r-00000000000000aa","r-00000000000399ab")
random.seed(399); N=180000; o=[]
for i in range(N+1):
    t=i/50; z=40*t/3600; o.append("s|%.3f|%.3f|%.3f|%.3f|%.3f"%(t,random.uniform(-1,1) if 0<i<N else 0,random.uniform(0,.2),z,random.uniform(0,6)))
o+=["v|%.3f|70.000|%.3f|100.000|12345.000|0.000"%(t,random.uniform(50,100)) for t in range(0,3601,3)]
body=head+"\n".join(o)+"\n"; print("sent",len(body.encode()),"bytes",body.count("\n"),"lines")
st,tx=S.http(base,"POST","/api/register",{"runner":"r-00000000000399ab","name":"Madeup"}); print("register",st); tok=json.loads(tx)["token"]
t0=time.time(); st,tx=S.http(base,"POST","/api/runs",body,tok,"text/plain"); print("POST /api/runs",st,tx[:200],"%.1f s"%(time.time()-t0))
st,tx=S.http(base,"GET","/api/spots/s-5a0ce0000399"); print("spot",st,tx[:500])
import re
m=re.search(r'"(?:id|run|number)"\s*:\s*(\d+)',tx)
for n in range(1,12):
    st,b=S.http(base,"GET","/api/runs/%d/file"%n)
    if st==200: print("run",n,"file",len(b),"has every sample:",b.count("\ns|"),"same samples:",[l for l in b.splitlines() if l.startswith("s|")]==[l for l in o if l.startswith("s|")],"v lines same:",[l for l in b.splitlines() if l.startswith("v|")]==[l for l in o if l.startswith("v|")])
