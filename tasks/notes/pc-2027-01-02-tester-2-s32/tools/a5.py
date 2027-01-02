# the second anchor from the other platform's top, then put down and finished
g.run("tp 655.3 108.6 -738.2 270","wait 1.5"); show("on top",me()); show(seek((270,),(50,45,55)),ln("press Fire1 3","wait .6",GA+"._anchor1",GA+"._anchor2")); r.shot("a5-1")
mk=r.mark(); show(ln("press Build 3","wait 1.2",GH)); show([q for q in ghosts()]); show(ln(P_("Build",648,-738,8),"wait 2")); g.run(P_("Stand",648,-752,0),"wait 1.2",*S.tilt(-8)); r.shot("a5-2"); show(errs(mk)); sheet4("a5",["a5-1","a5-2"])
# the big drying rack: is it in the book, and where does its blueprint go?
show([l[:150] for l in g.run("type CreateGui 9999 max=300",errors_ok=True)[0].lines][:3])
g.run(P_("Stand",610,-730,0),"wait 1"); show(ln(P_("Make","DryingRack"),"wait .6",GH+".transform.localPosition",GH+".transform.position",GH+".transform.parent",P_("Away"),P_("Make","DryingRackLite"),"wait .6",GH,GH+".transform.localPosition",P_("Away")))
