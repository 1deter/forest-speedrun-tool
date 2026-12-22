import sys,os,re,time,quick as q
gap=sys.argv[1]; pos=os.path.getsize(q.LOG)
q.bridge(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","go pc12-timed","wait 2","tp 814.59 86.20 621.46 90","wait "+gap,"tp 831.95 87.50 620.12 90","wait "+gap,"tp 861.34 86.64 618.83 90","wait 3"]+(["shot "+sys.argv[2],"wait 1"] if len(sys.argv)>2 else []))
time.sleep(3)
for l in q.log_since(pos).splitlines():
    if re.search(r"Upload|finished in|registered|Site board|Exception",l): print(re.sub(r"(token\S* )\S{12,}",r"\1<hidden>",l,flags=re.I)[:300])
