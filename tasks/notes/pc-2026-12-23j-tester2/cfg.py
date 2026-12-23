import sys,re
p=r"C:\ForestCopies\2\BepInEx\config\com.deter.forestoverlay.cfg"
b=open(p,"rb").read(); k,v=sys.argv[1].encode(),sys.argv[2].encode()
n,c=re.subn(rb"(?m)^("+k+rb" = )[^\r\n]*",lambda m:m.group(1)+v,b); assert c==1,c; open(p,"wb").write(n); print(k,v)
