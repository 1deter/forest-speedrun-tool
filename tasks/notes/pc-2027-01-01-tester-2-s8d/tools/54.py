BAG=lambda: [S.many(r,i) for i in (76,35,123,207,276,277)]
view_(); d0=drawn("a"); show("pot",potinfo(),"bag",BAG()); ingredient(); d1=drawn("b"); show("one in",potinfo(),"bag",BAG(),"new drawn",dict(d1-d0)); ingredient(True); d2=drawn("c"); show("two in",potinfo(),"bag",BAG(),"new",dict(d2-d1)); pic("two-in")
