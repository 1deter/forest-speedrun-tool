"""T-1970 1 to 3 at the title. t70.py <1|2|3>"""
import lib; from lib import *; import subprocess
from PIL import Image
def real(*a):
    r=subprocess.run([sys.executable,str(R)+"/scripts/sendinput.py",*map(str,a)],capture_output=True,text=True); r.returncode and print("input",(r.stdout+r.stderr)[-200:])
hover=lambda x,y:real("hover",0,x,y); click=lambda x,y:real("click",0,x,y)
OUT=Path("C:/ForestCopies/t57/t70"); OUT.mkdir(exist_ok=True); N=[]
def st(n,*c):
    G.run(*c,"wait .3","shot t_"+n,errors_ok=True); shots(OUT,["t_"+n]); N.append(n)
def grid(name,box=(60,40,1300,1080),cols=3,w=620):
    ims=[Image.open(OUT/("t_"+n+".png")).convert("RGB").crop(box) for n in N]; h=w*ims[0].height//ims[0].width; o=Image.new("RGB",(cols*w,-(-len(ims)//cols)*h))
    for i,m in enumerate(ims): o.paste(m.resize((w,h)),(i%cols*w,i//cols*h))
    o.save(OUT/(name+".jpg"),quality=85)
D="axis Vertical -1 0.2"; U="axis Vertical 1 0.2"
if __name__=="__main__":
    if e2e.in_game(G): e2e.to_title(t)
    G.run("wait 1"); click(190,632); time.sleep(1); hover(1500,900); st("0"); [st("d%d"%i,D) for i in range(1,6)]; grid("one")
