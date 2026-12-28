# sh.py <dir> <first> <step> <count> <cols> <crop x0,y0,x1,y1 of 960x540> <width>
import sys; from PIL import Image,ImageDraw
D,a,st,n,c,cr,w=sys.argv[1],*map(int,sys.argv[2:6]),tuple(map(int,sys.argv[6].split(","))),int(sys.argv[7]); h=int(w*(cr[3]-cr[1])/(cr[2]-cr[0]))
s=Image.new("RGB",(c*w,-(-n//c)*h))
for k in range(n):
    try: im=Image.open("C:/ForestCopies/t97/film/%s/%03d.jpg"%(D,a+k*st)).crop(cr).resize((w,h))
    except FileNotFoundError: break
    ImageDraw.Draw(im).text((4,4),str(a+k*st),fill="red"); s.paste(im,(k%c*w,k//c*h))
s.save("C:/ForestCopies/t97/out/v.jpg",quality=85)
