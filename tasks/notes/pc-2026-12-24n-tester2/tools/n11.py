from n10 import *
w=weather(); G_=lambda k:G.get(w,"WeatherSystem."+k); print(G_("State"),G_("Raining"),G_("RainDice"))
if str(G_("Raining"))!="True": R("call %s WeatherSystem.ForceRain 5"%w)
t0=time.time()
while time.time()-t0<40 and not (str(G_("Raining"))=="True" and "Raining" in str(G_("State"))): time.sleep(1)
print("%.0f s"%(time.time()-t0),G_("State"),G_("Raining")); R("shot rain"); shot("rain")
