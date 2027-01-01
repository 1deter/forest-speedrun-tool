MP=pair_up(enemies(60),filed(SV,60,CV)); show("captured pairs",MP)
for z in range(3): trial("c-restart%d"%(z+1),SV,CV,mp=MP,secs=6 if z<2 else 10)
