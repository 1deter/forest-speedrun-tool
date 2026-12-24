import os,sys,quick as q; from PIL import Image
o,c=sys.argv[1],int(sys.argv[2]); n=sys.argv[3:]; r=(len(n)+c-1)//c; s=Image.new("RGB",(c*640,r*360))
for i,k in enumerate(n): s.paste(Image.open(os.path.join(q.DIR,k+".png")).convert("RGB").resize((636,357)),(i%c*640,i//c*360))
s.save("../shots/%s.jpg"%o,quality=85)
