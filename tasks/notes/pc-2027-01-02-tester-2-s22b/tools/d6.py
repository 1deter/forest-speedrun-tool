# the end once more: paused jumps through each burn's last seconds, and played from well before
S.show(r,"e2e-s22-fire3"); S.view(r,"FirstPerson")
def there(): return any("ForestOverlay_Actor" in l and "[inactive]" not in l for l in g.run("find AnimalFire1 90",errors_ok=True)[0].lines)
for tag,ts in (("one",(8,12,13,14,14.5,15,15.5,16,17,17.4,17.8)),("two",(28,31,32,33,34,35,35.9,36.3))):
    o=[]
    for t in ts: g.run(*S.stand(r,t)); o.append((t,there()))
    show(tag,"paused jumps",o)
show("one played from 11",spans(playspan(11,8))); show("two played from 30",spans(playspan(30,7.5)))
