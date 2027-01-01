def a1(r,out): g.run("tp 640 95.25 -693 270","wait 2")
s.film(r,"e2e-t545-n",[(1.5,a1,"one"),(1,("wait 1",),"two"),(0,("wait 1",),"end")]); g.run("tp %.2f %.2f %.2f 270"%CN,"wait 4"); beside(); T0=there("before WATCH"); B=compact("before WATCH:")
m=s.show(r,"e2e-t545-n"); s.view(r,"FirstPerson"); g.run(*s.stand(r,s.known(r,"e2e-t545-n")["at"]["one"]["t"])); g.run("wait 2"); compact("in the replay:"); end(); g.run("wait 5"); o=compact("5 s after ESC:"); show("     ",same(B,o)); T1=there("after ESC"); show("   things:","ALIKE" if T0==T1 else "DIFFER","| log:",lines54(m),errs(m))
