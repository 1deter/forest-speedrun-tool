import re,os,glob
C=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay"; U=r"C:\ForestCopies\t70\un"
def spot(i,end="zone 650 400 -693 3"):
    open(C+r"\segments\%s.txt"%i,"w").write("[segment]\nid       = %s\nname     = %s\ncategory = Segments\nspawn    = 650 95.05 -693 0 0\nstart    = zone 650 135 -693 3\nend      = %s\n"%(i,i.replace("-"," "),end))
def run(i,route,src=None,U=U):
    for f in glob.glob(src or U+"\\"+i+"_*.run"):
        d=C+"\\runs\\"+i; os.makedirs(d,exist_ok=True); t=open(f,encoding="utf-8").read()
        t=re.sub(r"(?m)^runner\|.*\n","",t); t=re.sub(r"(?m)^route\|.*","route|"+route,t); t=re.sub(r"(?m)^anchor\|.*","anchor|"+i,t); open(d+"\\"+os.path.basename(f).split("_",1)[1],"w",encoding="utf-8",newline="\n").write(t); print(i,os.path.basename(f))
