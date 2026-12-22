exec(open("r8.py").read().split("fresh(); rs(B")[0])
PR="get %s._profiles"%B
def list_(l): rs(B,l)
fresh(); click(356,435); time.sleep(.2); rs(B,"RESET, list open, 1 click"); shot("ra-0"); click(356,368); time.sleep(.3); rs(B,"RESET 2nd click"); shot("ra-1")
fresh(); shot("ra-2"); click(90,467); time.sleep(.2); rs(B,"DELETE, list open, 1 click"); shot("ra-3"); click(90,400); time.sleep(.3); rs(B,"DELETE 2nd click"); shot("ra-4")
fresh(); click(168,400); typ("abc"); key(ENT); time.sleep(.3); rs(B,"DUPLICATE abc ENTER"); shot("ra-5")
subprocess.run([sys.executable,"sh.py","ra_all","3","480"]+ns); print("\n".join(log(p,"xception|rror")))
