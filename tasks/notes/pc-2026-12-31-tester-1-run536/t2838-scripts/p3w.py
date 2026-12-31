m3=s.show(r,W3); s.view(r,"FirstPerson")
for i,n in enumerate(("burn1","burn2","burn3","burn1","out")):
    g.run(*s.stand(r,out3["at"][n]["t"])); pic("s3-jump%d-%s"%(i,n)); show(n,"T",x.get(r,"_clock.T"),*["\n   "+q for q in ps()])
