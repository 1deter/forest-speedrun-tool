show([(a_[0],"to "+str(round(math.dist(a_[1],b_[1]),1)),"copy",round(min([math.dist(a_[1],c) for c in cp] or [99]),1)) for a_,b_ in zip(o8["o"],o8["o2"])],"copies",len(cp),cp[:3])
