import b,re,json
j=json.load(open("../out/bag3.json")); f=j["f"].replace("\\","/"); P="call static:RD625"; S="s-28a000000008"
t="\n".join(x for _,l in b.run("type HomeIcon",30) for x in l); h=re.search(r"(#-?\d+)",t).group(1)
t="\n".join(x for _,l in b.run("get %s HomeIcon._iconGo"%h,30) for x in l); g=re.search(r"= *(#-?\d+)",t).group(1)
L=["type HomeIcon","inspect "+g,"get %s GameObject.layer"%g,"type GUILayer","select "+S,"restart "+S,"waitidle 20","wait 1.5",P+"Rep Watch %s %s"%(f,S),"wait 1.2",P+"Rep At %.3f FirstPerson 100"%j["T"]["bag3_1"][0],"wait .4","shot h0","wait .2","set %s HomeIcon.enabled false"%h,"call %s GameObject.SetActive false"%g,"wait .1","shot h1","wait .2","get %s GUITexture.enabled"%g,"set %s HomeIcon.enabled true"%h,"call %s GameObject.SetActive true"%g,"wait .1","type GUILayer",P+"Rep Stop","wait 1"]
for c,r in b.run("\n".join(L),60):
    if c.startswith(("type","inspect","get")) or "rror" in " ".join(r): print(">",c[:60],"\n   "+"\n   ".join(x[:170] for x in r[:9]))
from PIL import Image
B=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\bridge"; o=Image.new("RGB",(800,300))
for i in (0,1): o.paste(Image.open(B+r"\h%d.png"%i).convert("RGB").crop((950,450,1200,640)).resize((395,300)),(i*400,0))
o.save("../out/hi.jpg")
