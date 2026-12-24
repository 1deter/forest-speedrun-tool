from ga3 import *
def raw(n): R(["call static:PC1 Shot %s/%s.png 2"%(OD,n),"wait .5"]); return Image.open(OD+"/%s.png"%n).convert("RGB")
rain(); free(650,95.2,-691,10,0); print("pin",Z("call static:An8 Pin ish_medium 1.6 0 0 false 0")); time.sleep(.6)
n=Z("call static:An8 Pin ish_medium 1.6 0 0 false 0"); nm=re.search(r"(Fish_medium\S+?) from",n).group(1)
h=re.findall(r"(#-?\d+)  \S*%s"%re.escape(nm),R(["find "+nm]))[0]
kids=[]
for c in("BillBoardSheen","BillBoardPickUp","splash_droplets_prefab"):
    k=re.search(r"#-?\d+",Z("call %s Transform.Find %s"%(h,c))); 
    if k: kids.append(k.group(0)); R(["call %s GameObject.SetActive true"%k.group(0)])
print(nm,kids); R(["wait .7"]); I_=[raw("raH")]; S("raHs",w=640); R(["call %s Back"%RA,"wait .3"]); I_.append(raw("raS")); S("raSs",w=640); R(["call %s Hide null"%RA,"wait .3"]); I_.append(raw("raH2")); S("raH2s",w=640)
for k in kids: R(["call %s GameObject.SetActive false"%k])
Z("call static:An8 Un")
o=Image.new("RGB",(1500,562))
for i,a in enumerate(I_): o.paste(a.resize((500,281)),(i*500,0)); o.paste(Image.open(SH+"/"+("raHs","raSs","raH2s")[i]+".jpg").resize((500,281)),(i*500,281))
o.save(SH+"/ra.jpg",quality=85); L=os.path.getsize(q.LOG); print("exceptions",sum("xception" in l for l in open(q.LOG,encoding="utf-8",errors="replace")))
