import re,sys
t=open(sys.argv[1],encoding="utf-8").read()
for part in t.split('> restart e2e-b')[1:]:
    part=part.split("[2",1)[0] if False else part
    n=[float(x) for x in re.findall(r"realtimeSinceStartup = ([\d.]+)",part)][:140]; s=[float(x) for x in re.findall(r"timeScale = ([\d.]+)",part)][:140]
    if len(n)<10: continue
    i=next((k for k,v in enumerate(s) if v==0),None); d=[(round(n[k]-n[0],2),round(n[k]-n[k-1],2)) for k in range(1,len(n)) if n[k]-n[k-1]>.09 and (i is None or k<=i+1)]
    m=re.search(r"ok \(([\d.]+) m?s\)",part)
    print(part.split("\n")[0][:12],"restart took",m and m.group(0),"stop at",i and round(n[i]-n[0],2),"scales",sorted(set(s[:i])),"samples",i,"long steps",d)
