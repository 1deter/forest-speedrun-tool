# a click on a row while Find is being typed in
w17.online(r); clear("k0"); i=find("k1","Aa filler 30"); r.real("click",0.1,int(i[0]+40),int(i[1]+i[3]/2)); g.run("wait 0.8"); onpage("30 picked"); field("k2"); typ(FIL); i=find("k3","Aa filler 33")
r.real("click",0.1,int(i[0]+40),int(i[1]+i[3]/2)); g.run("wait 0.8"); show("one click while typing",CF_()); onpage("k4"); r.real("click",0.1,int(i[0]+40),int(i[1]+i[3]/2)); g.run("wait 0.8"); show("second click",CF_()); onpage("k5"); clear("k6")
