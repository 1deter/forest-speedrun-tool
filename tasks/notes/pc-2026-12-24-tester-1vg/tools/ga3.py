from ga2p import *
def child(n):
    h=re.findall(r"(#-?\d+)  ForestOverlay_Actor_animal:"+n,R(["find ForestOverlay_Actor_animal"])); return re.search(r"#-?\d+",Z("call %s Transform.GetChild 0"%h[0])).group(0)
def look(p,d=2.,h=.7,pitch=15): R(["call %s._replayCam.Place %.2f,%.2f,%.2f %s 180"%(PM,p[0],p[1]+h,p[2]+d,pitch),"wait .4"])
def rain():
    w=re.search(r"(#-?\d+)  ",R(["type WeatherSystem"])).group(1); R(["call %s WeatherSystem.TurnOn Heavy"%w,"set %s WeatherSystem.State Raining"%w,"wait 1"]); print("rain",G(w+" WeatherSystem.State"),G(w+" WeatherSystem.Raining"),G(w+" WeatherSystem.CurrentType"))
def near(kind,r=60):
    R(["call static:A12 NearF %s %s %s/near.txt"%(kind,r,OD)]); return sorted([l.strip().split("|") for l in open(OD+"/near.txt")],key=lambda x:float(x[0]))
