from h import *
C=(140,360,980,640)
def row(): R(["tab views","wait .3"]); cl(280,304)
row(); hot("1D",SC["a"]); typ("428 79 -4"); S("c1",C); cl(1207,799); time.sleep(.4); at("clicked GO")
R(["tp 440 79 -10","wait .5"]); row(); typ("1 2"); key(ESC); at("ESC while typing 1 2"); S("c2",C)
row(); hot("1D",SC["a"]); typ("1 2"); key(ENT); S("c3",(0,300,2560,1664)); key(ESC); at("ENTER, ESC"); S("c4",C)
