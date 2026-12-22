from bw import *
def lights(r=6):
    t=R(["type Light %d"%r]); o=[]
    for h,rest in re.findall(r"^(#-?\d+)  (.*)$",t,re.M):
        x=re.findall(r" = (.*?)(?:  \(|$)",R(["get %s enabled"%h,"get %s intensity"%h,"get %s range"%h,"get %s transform.parent"%h,"get %s transform.root"%h]),re.M); o.append((h,rest[:70],x))
    return o
if __name__=="__main__":
    seek=lambda t:R(["call %s.Seek %.3f"%(CK,t-float(G(CK+".T")))])
    seek(20); time.sleep(.5)
    for l in lights(): print(l)
