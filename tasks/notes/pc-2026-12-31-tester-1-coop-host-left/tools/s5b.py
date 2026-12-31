from lib import *
a=mark("s5"); pic(sys.argv[1])
for x,m in ((h,a[0]),(j,a[1])):
    print(x.name,"view",x.get(LP,"Inventory.CurrentView"),"title",bool(C.at_title(x)),"host left:",len(re.findall("the host left the game",x.log_since(m))),"| lobby gone:",len(re.findall("the lobby's data is gone",x.log_since(m)))); say(x,m,"Co-op run|finished|end-crash|Run mode: attempt",8)
