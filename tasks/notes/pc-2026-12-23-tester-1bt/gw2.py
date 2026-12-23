from gr0 import *
j=json.load(open("../out/gate.json")); q(["select "+S,"restart "+S,"waitidle 20","wait .5"]); ask("~Rep Watch %s %s"%(j["f"].replace("\\","/"),S)); time.sleep(1.2)
q(["~Rep At 10.8 FirstPerson 1","wait .3"]); L=["~Rep Go"]; N_=16
for i in range(N_): L+=["wait .42","~Rep State","shot gq%d"%i]
ts=[re.search(r" t ([\d.]+)"," ".join(r))[1] for c,r in q(L,60) if "Rep State" in c]; time.sleep(.3); say(["~Rep Stop","wait 1"])
o=Image.new("RGB",(1920,270*4//1*1))
for i in range(N_):
    im=Image.open(BR+"\\gq%d.png"%i).convert("RGB").resize((480,270)); ImageDraw.Draw(im).text((5,5),"REPLAY playing %.4s"%ts[i],fill="yellow"); o.paste(im,(i%4*480,i//4*270))
o.resize((1440,810)).save("../out/gate2.jpg",quality=85)
