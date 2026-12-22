import b,re,sys
n=sys.argv[1]; P="call static:RD%s"%n
L=["menu","call player GameObject.SendMessage NotInACave","restart s-7e572a000001","wait 1.5",P+"Bu Put 640 -700 270",P+"Bu Make Dock","wait 0.8",P+"Bu Points 632,97.5,-690/620,97.5,-690","wait 0.8",P+"Bu Place","wait 1.5",P+"Bu ListC","shot k0",P+"Bu Build","wait 2",P+"Bu ListC","shot k1",P+"Bu Make Stairs","wait 0.8",P+"Bu Points 640,97.5,-708/648,101.5,-708","wait 0.8",P+"Bu Place","wait 1.5",P+"Bu Build","wait 1.5",P+"Bu ListC","shot k2",P+"Bu Put 650 -640 180","wait 2","wait 1"]
b.show(b.run("\n".join(L),60))
