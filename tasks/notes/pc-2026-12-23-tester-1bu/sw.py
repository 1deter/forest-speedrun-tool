"""sw.py <batch>: each command once: type, Enter, result; a picture tile each; 'a >> b' runs b after the picture to put it back"""
from cl import *
from PIL import ImageDraw
def one(l,wait=.35):
    o(); t(l); e(); time.sleep(wait); r=G(S_+".Result"); op=OP()
    if op: r="REFUSED "+" ".join(re.findall(r'Text = "(.*?)"',R(["get %s.Hint[%d].Text"%(S_,i) for i in range(3)]))); x()
    return r
def sweep(ls,name,cols=6,w=300):
    p0=pos(); tiles=[]
    for l in ls:
        a,_,b=l.partition(" >> "); r=one(a); im=GR(w); d=ImageDraw.Draw(im); d.rectangle((0,im.height-14,w,im.height),fill=(0,0,0)); d.text((3,im.height-13),a,fill=(255,255,0)); tiles.append(im)
        rb=one(b,.15) if b else ""
        print("%-34s %s%s"%(a,r[:230],"   | back: "+rb[:90] if b else ""),flush=True)
    h=tiles[0].height; im=Image.new("RGB",(cols*w,-(-len(tiles)//cols)*h))
    for k,a in enumerate(tiles): im.paste(a,((k%cols)*w,(k//cols)*h))
    im.save(SH+"/%s.jpg"%name,quality=80); time.sleep(2.2)
    print("LOG",L(p0,r"xception|\[Error|Error\]|onsole: (?!%s)"%"zzz",30,260))
B={}
B["a"]="""toggleworkscheduler off >> toggleworkscheduler on
togglecullinggrid off >> togglecullinggrid on
wsscaling off >> wsscaling on
lodmanagerscaling off >> lodmanagerscaling on
devicedebuginformation on >> devicedebuginformation off
allowsunshine off >> allowsunshine on
allowculling off >> allowculling on
allowdepthbuffer off >> allowdepthbuffer on
allowpostprocessing off >> allowpostprocessing on
forcerenderingpath forward >> forcerenderingpath useplayersettings
setvrrenderscale 1
antialiasing off >> antialiasing on
ambientocclusion off >> ambientocclusion on
motionblur off >> motionblur on
motionblursamples 8
terrainpixelerror 50 >> terrainpixelerror 5
toggleocclusionculling >> toggleocclusionculling
terrainrender off >> terrainrender on""".splitlines()
B["b"]="""togglefpsdisplay >> togglefpsdisplay
greebledrockscollision off >> greebledrockscollision on
debugvignettecontroller
refreshvignettecontroller
physics30fps on >> physics30fps off
targetframerate 60 >> targetframerate -1
birds off >> birds on
animals off >> animals on
astar off >> astar on
scioneyeadaption off >> scioneyeadaption on
allowasync off >> allowasync on
togglelowershadowsatextremelightangles off >> togglelowershadowsatextremelightangles on
togglesheenbillboards off >> togglesheenbillboards on
userigidbodyrotation on >> userigidbodyrotation off
capsulemode on >> capsulemode off
invisible on >> invisible off
playernetanimator off >> playernetanimator on
pmactivestatelabels on >> pmactivestatelabels off
lightingtimeofdayoverride night >> lightingtimeofdayoverride off""".splitlines()
if __name__=="__main__": sweep(B[sys.argv[1]][int(sys.argv[2]):int(sys.argv[3])],"sw_"+sys.argv[1]+sys.argv[2])
