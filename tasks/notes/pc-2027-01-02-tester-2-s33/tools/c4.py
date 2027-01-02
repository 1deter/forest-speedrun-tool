h=P.load_file(e2e.ROOT/"tests"/"rounds"/"47_edit_hud.py","r47h"); hl=h.lib(r); HW=lambda f: hl.hud(r,f); DN,UPK="E050","E048"
left=lambda n: [t[0].text.strip() for t in fr(n).texts() if t[0].text.strip() and t[0].ink[0]<420 and t[0].ink[1]<1000]
def lc(n): r.shot(n); cr(n+"-c",n,(20,60,460,620),330); return n+"-c"
r.real("click",0.1,90,421); g.run("wait 0.6"); show("list",left("c4-0")); N_=[lc("c4-0")]
K(DN); K(DN); K(UPK); K(DN); N_.append(lc("c4-1")); K("01"); show("ESC",left("c4-2")[:16]); N_.append(lc("c4-2"))
r.real("click",0.1,90,421); g.run("wait 0.6"); K(DN); K("1c",.8); show("ENTER",left("c4-3"),HW("_page")); N_.append(lc("c4-3"))
a=[Image.open(r.folder/(q+".jpg")) for q in N_]; o=Image.new("RGB",(1320,a[0].height)); [o.paste(i,(330*k,0)) for k,i in enumerate(a)]; o.save("C:/ForestCopies/s33-c4.jpg")
