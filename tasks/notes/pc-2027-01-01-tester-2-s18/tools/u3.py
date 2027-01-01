mk=r.mark(); r.real("hover",0.1,1100,700); r.real("wheel",0.2,15,-120,0.06); g.run("wait 0.5"); clk("u3-more","MORE"); r.real("hover",0.1,1100,700); r.real("wheel",0.2,15,-120,0.06); g.run("wait 0.5")
i=find("u3-cave","Cave"); show(texts("u3t")[30:][:60])
if i:
    r.real("click",0.1,int(i[0]+300),int(i[1]+i[3]/2)); g.run("wait 0.5"); pic("u3-open"); show("open",anyopen())
