from g2 import *
off=["h:1500,1330","w:.4"]; T=sys.argv[1]
run(["k:3C","w:.7"]+off+["g:%sp"%T,"c:215,243","w:.5"]+off+["g:%sl"%T],w=1000,out="k"+T)
