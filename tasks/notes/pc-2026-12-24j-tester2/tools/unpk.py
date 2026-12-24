import sys,zlib,struct
b=open(sys.argv[1],"rb").read()
for off in range(8,40):
    for w in (-15,15,31):
        try:
            d=zlib.decompressobj(w); o=d.decompress(b[off:]); 
            if len(o)>2000: open(sys.argv[2],"wb").write(o); print(off,w,len(o)); sys.exit()
        except zlib.error: pass
print("no")
