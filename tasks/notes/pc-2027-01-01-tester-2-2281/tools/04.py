MP=pair_up(enemies(60),filed(SV,60,CV))
trial("c-quick1",SV,CV,how="quick",mp=MP,secs=4); trial("c-quick2",SV,CV,how="quick",mp=MP,secs=4)
upset(); trial("c-full",SV,CV,how="full",up=False,secs=6,n=24)
