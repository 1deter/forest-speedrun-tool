from ob import *
print("\n".join(x[:150] for x in R("find Pages 20 all max=3","find Index 20 max=6")[0].lines)); 
act=[l for l in R("find SurvivalBook/Pages/ 20 max=60")[0].lines if re.search(r"Pages/[^/]+  \(",l)]; print([a[:110] for a in act])
off=[re.search(r"#-?\d+",a).group(0) for a in act]
R(*["call %s GameObject.SetActive false"%h for h in off],"call #-49448 GameObject.SetActive true","wait .6","shot y1","call #-49448 GameObject.SetActive false",*["call %s GameObject.SetActive true"%h for h in off],"press SurvivalBook","wait 1","shot y2")
sheet(["y1","y2"],1,"y.jpg")
from PIL import Image
a=Image.open(D+"shots/y1.png").convert("RGB"); w,h=a.size; a.crop((int(w*.18),int(h*.12),int(w*.85),int(h*.9))).resize((1200,785)).save(D+"shots/yc.jpg")
