# sheet.py out.jpg cols width crop(x0,y0,x1,y1 fractions or -) name...
import sys; from PIL import Image,ImageDraw
D=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\funny-allen-73408a\tests\e2e\reports\round35-20270101-205711"
o,c,w,cr=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]),sys.argv[4]; im=[]
for n in sys.argv[5:]:
    i=Image.open(D+"\\"+n+".png").convert("RGB"); W,H=i.size
    if cr!="-": a=[float(v) for v in cr.split(",")]; i=i.crop((int(a[0]*W),int(a[1]*H),int(a[2]*W),int(a[3]*H)))
    i=i.resize((w,i.size[1]*w//i.size[0])); ImageDraw.Draw(i).text((6,4),n,fill=(255,60,60)); im.append(i)
h=im[0].size[1]; s=Image.new("RGB",(c*w,-(-len(im)//c)*h))
for k,i in enumerate(im): s.paste(i,(k%c*w,k//c*h))
s.save(o,quality=82)
