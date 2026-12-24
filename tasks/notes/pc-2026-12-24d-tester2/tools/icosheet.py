import json,sys; from pathlib import Path; from PIL import Image,ImageDraw
f,sp,at=json.loads(Path("lastico.json").read_text()); f=Path(f); N=sys.argv[1].split(","); out=sys.argv[2]; cols=int(sys.argv[3]); box=tuple(map(int,sys.argv[4].split(","))); w=int(sys.argv[5]); h=int(w*(box[3]-box[1])/(box[2]-box[0])); tags=sys.argv[6].split("|") if len(sys.argv)>6 else ["run","rep"]
o=Image.new("RGB",(cols*(w+4),-(-len(N)//cols)*(h*len(tags)+6)))
for i,n in enumerate(N):
    for j,g in enumerate(tags):
        im=Image.open(f/("%s_%s.png"%(g,n))).convert("RGB").crop(box).resize((w,h),Image.LANCZOS); ImageDraw.Draw(im).text((4,3),g+" "+n,fill="red"); o.paste(im,(i%cols*(w+4),i//cols*(h*len(tags)+6)+j*h))
o.save("C:/ForestCopies/t55/"+out,quality=88)
