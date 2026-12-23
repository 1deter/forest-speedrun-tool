from R import *
M="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"
def play(tag,t0,sp,n,iv):
    L=["~Rep At %.2f FirstPerson 1"%t0,"wait .4","set %s._clock.Speed %s"%(M,sp),"set %s._clock.Paused false"%M]
    for i in range(n): L+=["get %s._clock.T"%M,"shot %s%d"%(tag,i),"wait %.2f"%iv]
    L+=["set %s._clock.Paused true"%M,"set %s._clock.Speed 1"%M]
    bl=q(L,60); return [float(re.search(r"= (-?[\d.]+)",val([b]))[1]) for b in bl if b[0].endswith("._clock.T")]
def strip(tag,Ts,cols,out,B=(60,800,760,1040),w=440):
    h=w*(B[3]-B[1])//(B[2]-B[0]); n=len(Ts); o=Image.new("RGB",(cols*w,-(-n//cols)*h))
    for i,t in enumerate(Ts):
        m=Image.open(BR+"\\%s%d.png"%(tag,i)).convert("RGB").crop(B).resize((w,h)); ImageDraw.Draw(m).text((w-60,3),"%s"%t,fill="yellow"); o.paste(m,(i%cols*w,i//cols*h))
    o.save("../out/%s.jpg"%out,quality=85); return o
if __name__=="__main__":
    a=play("pa",15.6,1,12,.12); b_=play("pb",15.6,.25,12,.3); print(a,b_)
    # jumps: the shot straight after the jump; then 1.2 s later paused
    J=[40,0,16.21,2.76,24.19,16.21]; L=[]
    for i,t in enumerate(J): L+=["~Rep At %.2f FirstPerson 1"%t,"wait .02","shot pj%d"%(2*i),"wait 1.1","shot pj%d"%(2*i+1),"wait .05"]
    q(L,60)
    A=strip("pa",a,4,"pa"); B_=strip("pb",b_,4,"pb"); C=strip("pj",sum([["%s next frame"%t,"%s +1.1s"%t] for t in J],[]),4,"pj")
    o=Image.new("RGB",(1760,A.height+B_.height+C.height)); y=0
    for m in (A,B_,C): o.paste(m,(0,y)); y+=m.height
    o.save("../out/s3.jpg",quality=85)
