out=s.film(r,"e2e-fireA",[(20,("wait 0.1",),"t20")],state={"hands":True}); P1=out["place"]
show("film",out["at"],out["said"])
try2("r1a","e2e-fireA",(0.2,1.5,3,5,7,9,12,14.5),P1)
