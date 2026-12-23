from rb import *
p=os.path.getsize(q.LOG); tm=time.time()
def one(n,f):
    a=state(); m=more(); f(); time.sleep(.05); b_=state(); m2=more(); o=watch(3.6,.1,False)
    print("%-10s before %s | after %s | %s -> %s | away at %s"%(n,a,b_,m,m2,[x[0] for x in o if "0.00" in str(x[1])]))
SETS={"a":[("SPACE",lambda:key("39")),("back 5",lambda:arrow(0x25)),("fwd 5",lambda:arrow(0x27)),("frame .",lambda:key("34")),("frame ,",lambda:key("33")),("V",lambda:key("2F")),("V",lambda:key("2F")),("V",lambda:key("2F"))],
 "b":[("slower",lambda:arrow(0x28)),("faster",lambda:arrow(0x26)),("1",lambda:key("02")),("1",lambda:key("02")),("2",lambda:key("03")),("2",lambda:key("03")),("3",lambda:key("04")),("3",lambda:key("04")),("shift+left",lambda:arrow(0x25,True))]}
for n,f in SETS[sys.argv[1]]: one(n,f)
print("bar up x%d, away x%d"%(len(log(p,"the bar up")),len(log(p,"the bar away"))))
