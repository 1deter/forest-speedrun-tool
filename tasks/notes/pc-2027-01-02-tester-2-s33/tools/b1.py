# T-1970 4, the pause menu's Options: every page walked down by the pad's axis
for p_ in ("gameplay","controls","display"):
    o4.open_options(r,p_); hov(1500,980); show(p_,"rows",rowsv(),"sliders",slv())
    w_=[stp() for _ in range(9)]; show(p_,"lit",[nm_(v) for v in w_]); r.shot("b1-"+p_)
    w_=[stp(1) for _ in range(3)]; show("up",[nm_(v) for v in w_]); r.shot("b1u-"+p_)
    sm("b1-"+p_,w=620); sm("b1u-"+p_,w=620)
sheet_=[Image.open("C:/ForestCopies/s32-%s-%s.jpg"%(a,p_)) for p_ in ("gameplay","controls","display") for a in ("b1","b1u")]
h_=sheet_[0].height; o=Image.new("RGB",(1240,h_*3)); [o.paste(i,(k%2*620,k//2*h_)) for k,i in enumerate(sheet_)]; o.save("C:/ForestCopies/s33-b1.jpg")
