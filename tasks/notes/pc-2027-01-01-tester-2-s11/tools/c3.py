t0=time.time(); mk=r.mark(); n=w17.NAMES[w17.LONG]; CP="call %s %s.%s "%(e2e.PLUGIN,g.mod("practice"),"%s")
on=r.site.server.RequestHandlerClass.online
for i in range(40):
    sid="s-0000000bb%03d"%i; on[sid]=("Aa filler %02d"%i,"Tester"); r.site.spots[sid]=w17.text(w17.NEXT).replace(w17.NEXT,sid).replace(w17.NAMES[w17.NEXT],"Aa filler %02d"%i)
w17.online(r); show("list",w17.web(r,"WebSpots.Count"))
# 1: another spot, not downloaded, clicked on ONLINE; then the command
i=find("d1","Aa filler 03"); r.real("click",0.2,int(i[0]+40),int(i[1]+i[3]/2)); g.run("wait 1.5"); onpage("clicked"); pic("d1b"); show("spot says",L.do(r,"spot "+n,1,2.5)); g.run("wait 1"); K("3c",1.2); pic("d2"); onpage("after 1"); show("row in view",bool(find("d2x",n[:20],part=True)))
show("errs",errs(mk),round(time.time()-t0))
