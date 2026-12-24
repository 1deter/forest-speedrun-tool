import sys; from PIL import Image
D=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\bridge"+"\\"
rows=[r.split(",") for r in sys.argv[2:]]; w,h=640,416
s=Image.new("RGB",(w*len(rows[0]),h*len(rows)))
for j,r in enumerate(rows):
    for i,n in enumerate(r): s.paste(Image.open(D+n+".png").convert("RGB").resize((w,h)),(i*w,j*h))
s.save(sys.argv[1],quality=85)
