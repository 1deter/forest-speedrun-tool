def there(r,out): by_z(); show("run at",d.here(r)); r.shot("8-run-there")
def away(r,out): g.run("tp 749.4 78.6 614.6 270","wait 2")
m=r.mark(); out=s.film(r,"e2e-tap-r2",[(1,there,"there"),(1.5,away,"away"),(0,("wait 1",),"end")]); show({k:round(v["t"],2) for k,v in out["at"].items()},errs(m))
