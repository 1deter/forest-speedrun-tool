exec(open("rs2.py").read().split("for a in sys.argv")[0])
def T(l):
    t=R(["type mutantTypeSetup 80"]); n=re.search(r"(\d+) object",t); rows=re.findall(r"^#-?\d+\s+(.*?)\s+\(([^)]*)\)\s+([\d.]+) m",t,re.M); print(l,"objects",n and n.group(1),"near<150",sum(float(r[2])<150 for r in rows)); return rows
r=T("now"); print("\n".join("%s (%s) %s"%x for x in r)[:3500])
a=sys.argv[1:]
for k in a:
    if k=="p": R(["restart zzt119w","wait 6"]); cn("plain"); T("plain")
    else: rep(.3); T("after replay")
