"""inj.py: cave runs as this install's own into the copy's runs folder (game may run; restart another spot, then the spot, to load them)"""
import re,glob,os
R=r"C:\ForestCopies\3\BepInEx\config\ForestOverlay\runs"
for src,sp,nm in(("pcave","s-16a000000001","20261222_104705_9.928.run"),("cavewet","s-51a000000004","20261222_145939_4.490.run"),("hcave","s-17a000000002","20261222_071626_13.072.run")):
    s=open(r"C:\ForestCopies\x3\runs\%s.run"%src,"rb").read()
    s=re.sub(rb"route\|[^\n]*\n",b"",s,1); s=re.sub(rb"runner\|[^\r\n]*",b"runner|r-1617a924a578422d|deter",s,1)
    for f in glob.glob(R+"\\"+sp+"\\"+nm+"*"): os.remove(f)
    os.makedirs(R+"\\"+sp,exist_ok=True); open(R+"\\"+sp+"\\"+nm,"wb").write(s); print(sp,nm)
