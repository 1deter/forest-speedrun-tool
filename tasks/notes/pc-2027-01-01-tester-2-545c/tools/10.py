for y in range(1):
    b("set player Transform.position 598.94,69.11,940.89","set player Transform.eulerAngles 0,104,0","wait 0.3","player","axis Vertical 1 2.5","wait 2.7","player"); pic("10-door")
    g.run("press Take","wait 0.8","wait 4"); b("player"); pic("10-fin")
show("results",G("runresults","_resultsOpen")); show(texts("10-t")[:45])
