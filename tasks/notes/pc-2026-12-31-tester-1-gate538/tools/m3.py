g.run("tp 652.00 %.2f -683.00 270"%P1[1],"wait 0.5"); show("near the shell",[l.strip()[:110] for l in g.run("find urtle 12 max=12","find ortoise 12 max=12",errors_ok=True)[0].lines],[l.strip()[:110] for l in g.run("find ortoise 12 max=12",errors_ok=True)[0].lines]); view_from((649.8,93,-681.5)); pic("shell-live")
dying("b1",W,8,(0.2,),True,3)
