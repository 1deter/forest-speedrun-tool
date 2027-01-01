c=out["at"]["bush-in"]["camera"]; show(c,out.get("off")); BB.clean(r); g.run("tp %.1f %.1f %.1f 270"%(c[0],c[1]+1,c[2]),"wait 3")
show("bushes",S.nearest(r,"BushDamage",12)[:3],"bend",S.nearest(r,"touchBendingCollisionGS",12)[:4])
