"""newrun_watch.py <tag> <newrun args...>: start, burst shots for 9 s from the control line, print log lines"""
import sys,os,time,re; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import quick as q
tag=sys.argv[1]; pos=os.path.getsize(q.LOG)
print(q.bridge(["newrun "+" ".join(sys.argv[2:])],60)[-400:])
end=time.time()+150
while time.time()<end:
    l=q.log_since(pos)
    if re.search(r"plane axe|at control",l,re.I): break
    time.sleep(0.1)
c=[]
for i in range(24): c+=["shot %s-%02d"%(tag,i),"wait 0.35"]
q.bridge(c,90); time.sleep(1)
for x in q.log_since(pos).splitlines():
    if re.search(r"plane axe|control|Hundred|New game start|Run mode|collected|NOT OK|ERROR|Exception",x,re.I): print(x[:600])
