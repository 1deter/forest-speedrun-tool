exec(open("C:/ForestCopies/t144/tools/A.py").read())
def st(w): show(w,exact(),text(),"joined",o.of(r,"_sensJoined"))
m=r.mark()
clk(709,592); st("untick (CM)"); cap("5a")
# joined: X 487, tick 540, unit 592, dpi 645, smoothing 697
clk(600,592); st("GAME, joined"); cap("5b"); rows()
clk(700,487,.4); typ("50"); typ("ENTER"); time.sleep(.4); st("50 typed at GAME")
clk(660,592); st("CM"); cap("5c")
for t in ("20","100000","abc"):
    clk(700,645,.4); typ(t); time.sleep(.2); cap("5d"+t[0]); typ("ENTER"); time.sleep(.5); st("DPI "+t); r.shot("full"+t)
cap("5e")
clk(700,645,.4); typ("1600"); clk(707,592); st("1600 half typed, click IN"); cap("5f")
clk(700,645,.4); typ("800"); clk(600,592); st("800 half typed, click GAME")
clk(660,592); st("CM"); 
clk(709,540); st("tick, equal values, CM"); cap("5g"); rows()
clk(700,541,.4); typ("20"); typ("ENTER"); time.sleep(.4); st("20 typed into Y"); cap("5h")
sheet("s5","5a","5b","5c","5d2","5d1","5da","5e","5f","5g","5h")
said(m,"OptionMenus: |\\[Warning|\\[Error|Exception"); show(r.folder)
