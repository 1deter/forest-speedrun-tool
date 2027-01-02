h=P.load_file(e2e.ROOT/"tests"/"rounds"/"47_edit_hud.py","r47h"); hl=h.lib(r); HW=lambda f: hl.hud(r,f)
def at_(n,t): 
    i=find(n,t,True,True); return (int(i[0]+i[2]/2),int(i[1]+i[3]/2)) if i else None
def left(n): return [t[0].text.strip() for t in fr(n).texts() if t[0].text.strip() and t[0].ink[0]<420 and t[0].ink[1]<1000]
N_=[]
def lc(n): r.shot(n); cr(n+"-c",n,(0,0,460,420),330); N_.append(n+"-c")
r.real("click",0.1,110,412); g.run("wait 0.6"); show("item page",left("c5-0"),HW("_page")); lc("c5-0")
q=at_("c5-t","text before"); show(q)
if q:
    r.real("click",0.1,350,q[1]); g.run("wait 0.4"); [K(c,.15) for c in ("2d","2d","15")]; show("typed",left("c5-1")); lc("c5-1"); K("1c",.6); show("ENTER",left("c5-2"),HW("_page")); lc("c5-2")
    r.real("click",0.1,350,q[1]); g.run("wait 0.4"); [K(c,.15) for c in ("2c","2c")]; lc("c5-3"); K("01",.6); show("ESC",left("c5-4"),HW("_page"),HW("Editing")); lc("c5-4")
a=[Image.open(r.folder/(q_+".jpg")) for q_ in N_]; o=Image.new("RGB",(330*len(a),a[0].height)); [o.paste(i,(330*k,0)) for k,i in enumerate(a)]; o.save("C:/ForestCopies/s33-c5.jpg")
