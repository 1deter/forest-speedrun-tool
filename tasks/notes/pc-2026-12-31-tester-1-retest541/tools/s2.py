exec(open("C:/ForestCopies/t145/tools/A.py").read())
clk(1300,950,.3)
exec(open("C:/ForestCopies/t145/tools/p4b.py").read().split("\n",1)[1])
b("get static:ForestOverlay.Modules.OptionMenusModule NameSize","get static:ForestOverlay.Modules.OptionMenusModule NameBold","get static:ForestOverlay.Modules.OptionMenusModule NameWhite")
for w,x in (("l",150),("m",400)):
    clk(x,697,.3)
    for i in range(5): cap("k%s%d"%(w,i),(560,680,760,715)); time.sleep(.13)
    clk(1300,950,.4)
sheet("caret",*["k%s%d"%(w,i) for w in "lm" for i in range(5)])
