"""rec.py out|false|true: the RecordActors line of the copy's config (game closed)"""
import sys,re
p="C:/ForestCopies/2/BepInEx/config/com.deter.forestoverlay.cfg"; d=open(p,"rb").read()
n=re.sub(rb"RecordActors = \w+\r?\n",b"" if sys.argv[1]=="out" else b"RecordActors = "+sys.argv[1].encode()+b"\r\n",d); open(p,"wb").write(n); print(sys.argv[1],n!=d,re.findall(rb"\nRecordActors = \w+",n))
